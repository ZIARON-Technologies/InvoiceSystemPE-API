using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Registro, inicio y cierre de sesión. El token de acceso va en la respuesta (el frontend lo guarda solo en
/// memoria); el de refresco, en una cookie HttpOnly.
/// </summary>
[Route("api/auth")]
[OrigenConfiable]
public class AuthController(IAutenticacionService autenticacion, IMiPerfilService perfil) : ApiController
{

    public sealed record RegistroRequest(string Nombres, string ApellidoPaterno, string ApellidoMaterno, string Correo, string Clave);

    public sealed record InicioSesionRequest(string Correo, string Clave);

    public sealed record CambiarEmpresaRequest([property: System.Text.Json.Serialization.JsonRequired] Guid IdPublico);

    public sealed record RecuperarClaveRequest(string Correo);

    public sealed record ReenviarConfirmacionRequest(string Correo);

    public sealed record ConfirmarCorreoRequest(string Token);

    public sealed record RestablecerClaveRequest(string Token, string ClaveNueva);

    /// <summary>Token del enlace de recuperación o invitación que se abre.</summary>
    /// <param name="Token">Token del enlace del correo.</param>
    public sealed record AbrirEnlaceRequest(string Token);

    /// <summary>Segundo paso del inicio de sesión con verificación en dos pasos.</summary>
    /// <param name="Desafio">Desafío recibido en la respuesta de <c>iniciar-sesion</c>.</param>
    /// <param name="Codigo">Seis dígitos de la aplicación autenticadora o un código de recuperación (<c>ABCDE-FGHJK</c>).</param>
    public sealed record SegundoFactorRequest([property: System.Text.Json.Serialization.JsonRequired] Guid Desafio, string Codigo);

    /// <summary>Pedido de un código de recuperación por correo.</summary>
    /// <param name="Correo">Correo de la cuenta.</param>
    public sealed record CodigoRecuperacionRequest(string Correo);

    /// <summary>Restablecer la contraseña con el código recibido por correo.</summary>
    /// <param name="Correo">Correo de la cuenta.</param>
    /// <param name="Codigo">Código de seis dígitos recibido por correo.</param>
    /// <param name="ClaveNueva">Contraseña nueva.</param>
    public sealed record RestablecerConCodigoRequest(string Correo, string Codigo, string ClaveNueva);

    /// <summary>Pide un código de respaldo al celular verificado durante el segundo paso.</summary>
    /// <param name="Desafio">Desafío recibido al validar la contraseña.</param>
    /// <param name="Canal">Mensaje de texto, llamada o WhatsApp.</param>
    public sealed record CodigoTelefonoDesafioRequest([property: System.Text.Json.Serialization.JsonRequired] Guid Desafio, [property: System.Text.Json.Serialization.JsonRequired] CanalVerificacion Canal);

    /// <summary>Confirma el correo con el código de 6 dígitos.</summary>
    /// <param name="Correo">Correo de la cuenta.</param>
    /// <param name="Codigo">Código recibido.</param>
    public sealed record ConfirmarCorreoConCodigoRequest(string Correo, string Codigo);

    /// <summary>
    /// Crea la cuenta y su período de prueba. No inicia sesión ni entrega tokens: la persona debe entrar
    /// expresamente con sus credenciales.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("registro")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(RegistroRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.RegistrarAsync(new SolicitudRegistro(request.Nombres ?? "", request.ApellidoPaterno ?? "", request.ApellidoMaterno ?? "", request.Correo ?? "", request.Clave ?? ""), cancellationToken);

        if (resultado.Status)
        {
            return StatusCode(StatusCodes.Status201Created, resultado);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Inicia sesión. Cierra las sesiones abiertas en otros navegadores (sesión única). Con una sola empresa entra
    /// con ella; con varias, la sesión empieza sin empresa hasta que el usuario elija.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("iniciar-sesion")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<SesionDatos>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<DesafioSegundoFactorDatos>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> IniciarSesion(InicioSesionRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.IniciarSesionPublicaAsync(new SolicitudInicioSesion(request.Correo ?? "", request.Clave ?? ""), Cliente(), cancellationToken);

        if (resultado.Status)
        {
            if (resultado.Value is SesionDatos sesion)
            {
                CookieRefresco.Escribir(Response, sesion.RefreshToken, sesion.RefreshTokenExpires);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
        else
        {
            if (resultado.AuthenticationError is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Segundo paso del inicio de sesión cuando la cuenta tiene verificación en dos pasos. Recibe el desafío que
    /// entregó <c>iniciar-sesion</c> (respuesta 202) y el código de la aplicación autenticadora o un código de
    /// recuperación; si es correcto, abre la sesión igual que un inicio normal. Cada código incorrecto resta un
    /// intento del desafío y suma al bloqueo progresivo de la cuenta (423).
    /// </summary>
    /// <param name="request">Desafío y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La sesión abierta o el motivo del rechazo.</returns>
    [AllowAnonymous]
    [HttpPost("segundo-factor")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<SesionDatos>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> SegundoFactor(SegundoFactorRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.VerificarSegundoFactorPublicoAsync(new SolicitudSegundoFactor(request.Desafio, request.Codigo ?? ""), Cliente(), cancellationToken);

        if (resultado.Status)
        {
            if (resultado.Value is SesionDatos sesion)
            {
                CookieRefresco.Escribir(Response, sesion.RefreshToken, sesion.RefreshTokenExpires);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
        else
        {
            if (resultado.AuthenticationError is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Renueva la sesión con la cookie (al recargar la página o cuando vence el token de acceso).
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("renovar")]
    [ProducesResponseType<ApiResponse<SesionDatos>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Renovar(CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.RenovarPublicaAsync(CookieRefresco.Leer(Request), Cliente(), cancellationToken);

        if (resultado.Status)
        {
            if (resultado.Value is SesionDatos sesion)
            {
                CookieRefresco.Escribir(Response, sesion.RefreshToken, sesion.RefreshTokenExpires);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
        else
        {
            if (resultado.AuthenticationError is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Cierra la sesión actual y elimina la cookie de refresco.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("cerrar-sesion")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CerrarSesion(CancellationToken cancellationToken)
    {
        await autenticacion.CerrarSesionAsync(CookieRefresco.Leer(Request), cancellationToken);
        CookieRefresco.Borrar(Response);

        return NoContent();
    }

    /// <summary>
    /// Pasa la sesión a otra empresa del usuario.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [Authorize]
    [HttpPost("empresa")]
    [ProducesResponseType<ApiResponse<SesionDatos>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CambiarEmpresa(CambiarEmpresaRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.CambiarEmpresaPublicaAsync(CookieRefresco.Leer(Request), request.IdPublico, Cliente(), cancellationToken);

        if (resultado.Status)
        {
            if (resultado.Value is SesionDatos sesion)
            {
                CookieRefresco.Escribir(Response, sesion.RefreshToken, sesion.RefreshTokenExpires);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
        else
        {
            if (resultado.AuthenticationError is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Cambia la contraseña del usuario de la sesión y cierra las sesiones de otros navegadores (la de este se
    /// mantiene: por eso va bajo /api/auth, donde viaja la cookie). Tras cambiar una contraseña temporal, el
    /// frontend llama a /renovar para recibir un token completo.
    /// </summary>
    /// <param name="cambio">Valor de entrada 'cambio'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [Authorize]
    [HttpPost("cambiar-clave")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CambiarClave(CambioClave cambio, CancellationToken cancellationToken)
    {
        var operationResponse = await perfil.CambiarClaveAsync(UsuarioActual, cambio, CookieRefresco.Leer(Request), cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Pide el enlace para crear una contraseña nueva. Responde igual exista o no el correo.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("recuperar-clave")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecuperarClave(RecuperarClaveRequest request, CancellationToken cancellationToken)
    {
        var response = await autenticacion.SolicitarRecuperacionAsync(request.Correo, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Solicita otro enlace para confirmar el correo. La respuesta no revela el estado de la cuenta.</summary>
    /// <summary>
    /// Indica si el envío de correos está activo (recuperar contraseña, confirmar correo e invitaciones). Es un dato
    /// general del sistema, igual para cualquier visitante: no revela si un correo tiene cuenta.
    /// </summary>
    /// <returns><c>true</c> si hay proveedor de correo configurado.</returns>
    [AllowAnonymous]
    [HttpGet("correo-activo")]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public IActionResult CorreoActivo()
    {
        return Ok(ApiResponse<bool>.Ok(autenticacion.CorreoActivo));
    }

    /// <summary>
    /// Envía por correo un código de seis dígitos para restablecer la contraseña (alternativa al enlace). Siempre
    /// responde 202, exista o no el correo. Sin proveedor de correo configurado no se envía nada.
    /// </summary>
    /// <param name="request">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [AllowAnonymous]
    [HttpPost("recuperar-clave/codigo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecuperarClaveConCodigo(CodigoRecuperacionRequest request, CancellationToken cancellationToken)
    {
        var response = await autenticacion.SolicitarCodigoRecuperacionAsync(request.Correo, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Restablece la contraseña con el código recibido por correo. El código vence a los minutos configurados
    /// (<c>Correo:MinutosVigenciaCodigo</c>) y se anula tras <c>Correo:IntentosCodigo</c> intentos. Cierra todas
    /// las sesiones abiertas.
    /// </summary>
    /// <param name="request">Correo, código y contraseña nueva.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [AllowAnonymous]
    [HttpPost("restablecer-clave/codigo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RestablecerClaveConCodigo(RestablecerConCodigoRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await autenticacion.RestablecerClaveConCodigoAsync(request.Correo, request.Codigo, request.ClaveNueva, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    [AllowAnonymous]
    [HttpPost("reenviar-confirmacion")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ReenviarConfirmacion(ReenviarConfirmacionRequest request, CancellationToken cancellationToken)
    {
        var response = await autenticacion.SolicitarConfirmacionCorreoAsync(request.Correo, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Envía un código de 6 dígitos para confirmar el correo (alternativa al enlace, por ejemplo si el enlace se abre
    /// en otro equipo). Responde 202 exista o no la cuenta; cada cuenta tiene un máximo de correos por hora.
    /// </summary>
    /// <param name="request">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>202 siempre.</returns>
    [AllowAnonymous]
    [HttpPost("reenviar-confirmacion/codigo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ReenviarConfirmacionConCodigo(ReenviarConfirmacionRequest request, CancellationToken cancellationToken)
    {
        var response = await autenticacion.SolicitarCodigoConfirmacionAsync(request.Correo, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Confirma el correo con el código de 6 dígitos (vence y admite pocos intentos).</summary>
    /// <param name="request">Correo y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si quedó confirmado; 400 con un mensaje neutro si el código no sirve.</returns>
    [AllowAnonymous]
    [HttpPost("confirmar-correo/codigo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmarCorreoConCodigo(ConfirmarCorreoConCodigoRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await autenticacion.ConfirmarCorreoConCodigoAsync(request.Correo, request.Codigo, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Durante el segundo paso, envía un código de respaldo al celular verificado (mensaje, llamada o WhatsApp). Un
    /// envío por desafío. Después, <c>segundo-factor</c> acepta también ese código.
    /// </summary>
    /// <param name="request">Desafío y canal.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió.</returns>
    [AllowAnonymous]
    [HttpPost("segundo-factor/telefono")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<DestinoRespuesta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CodigoTelefonoDesafio(CodigoTelefonoDesafioRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacion.EnviarCodigoTelefonoDesafioAsync(new SolicitudCodigoTelefonoDesafio(request.Desafio, request.Canal), cancellationToken);
        if (resultado.Status)
        {
            return Ok(resultado);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }


    /// <summary>Confirma la cuenta mediante un enlace de un solo uso enviado al correo registrado.</summary>
    [AllowAnonymous]
    [HttpPost("confirmar-correo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmarCorreo(ConfirmarCorreoRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await autenticacion.ConfirmarCorreoAsync(request.Token, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Abre el enlace de recuperación o de invitación: el token del correo deja de servir y se responde otro, válido
    /// solo unos minutos (<c>Correo:MinutosFormularioRecuperacion</c>) para el formulario abierto. Abrir el mismo enlace
    /// otra vez responde 400 y hay que pedir uno nuevo.
    /// </summary>
    /// <param name="request">Token del enlace del correo.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>200 con el token del formulario, o 400 si el enlace venció o ya se abrió.</returns>
    [AllowAnonymous]
    [HttpPost("restablecer-clave/abrir")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<EnlaceRecuperacionAbierto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AbrirEnlaceRecuperacion(AbrirEnlaceRequest request, CancellationToken cancellationToken)
    {
        var response = await autenticacion.AbrirEnlaceRecuperacionAsync(request.Token, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Restablece la contraseña con el token del formulario (o del enlace, si no se abrió antes). Es de un solo uso y
    /// cierra todas las sesiones.
    /// </summary>
    /// <param name="request">Token y contraseña nueva.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si se cambió, 400 si el token venció o la contraseña no cumple las reglas.</returns>
    [AllowAnonymous]
    [HttpPost("restablecer-clave")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RestablecerClave(RestablecerClaveRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await autenticacion.RestablecerClaveAsync(request.Token, request.ClaveNueva, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private ClienteSesion Cliente()
    {
        return new(HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
    }
}