using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Centro de seguridad de la persona que inició sesión: estado de su protección y verificación en dos pasos (TOTP)
/// opcional, compatible con Microsoft Authenticator, Google Authenticator y cualquier aplicación RFC 6238.
/// No depende de una empresa activa.
/// </summary>
[Authorize]
[Route("api/perfil/seguridad")]
public class SeguridadCuentaController(ISeguridadCuentaService seguridad, IAutenticacionService autenticacion) : ApiController
{
    /// <summary>
    /// Estado de la protección de la cuenta: correo confirmado, verificación en dos pasos, códigos de recuperación
    /// disponibles, celular y los canales con proveedor para verificarlo (vacío mientras no haya proveedor).
    /// </summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    [HttpGet]
    [ProducesResponseType<ApiResponse<EstadoSeguridad>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Estado(CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.ObtenerEstadoAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Empieza a activar la verificación en dos pasos: genera una clave nueva (guardada cifrada y pendiente de
    /// confirmar) y devuelve la URI <c>otpauth://</c>, el código QR ya dibujado (PNG en data URI, generado en el
    /// servidor) y la clave para escribirla a mano. Responde 409 si ya está activa.
    /// </summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/iniciar")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<ConfiguracionMfa>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> IniciarMfa(CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.IniciarConfiguracionAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Activa la verificación en dos pasos si el primer código de la aplicación es correcto. Devuelve los códigos
    /// de recuperación una sola vez: la API guarda solo su hash.
    /// </summary>
    /// <param name="solicitud">Código de seis dígitos que muestra la aplicación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/confirmar")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<CodigosRecuperacionGenerados>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmarMfa(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.ConfirmarConfiguracionAsync(UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Genera códigos de recuperación nuevos (los anteriores dejan de servir). Pide un código vigente de la
    /// aplicación. Se muestran una sola vez.
    /// </summary>
    /// <param name="solicitud">Código de seis dígitos que muestra la aplicación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/codigos-recuperacion")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<CodigosRecuperacionGenerados>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegenerarCodigos(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.RegenerarCodigosAsync(UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Desactiva la verificación en dos pasos. Exige la contraseña actual y un código de la aplicación (o un
    /// código de recuperación); borra la clave cifrada y los códigos de recuperación.
    /// </summary>
    /// <param name="solicitud">Contraseña actual y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/desactivar")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DesactivarMfa(SolicitudDesactivarMfa solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.DesactivarAsync(UsuarioActual, solicitud, cancellationToken);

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
    /// Envía un código al celular del perfil (mensaje de texto, llamada o WhatsApp, según los canales disponibles)
    /// para verificarlo. El celular verificado es solo un respaldo: nunca reemplaza a la aplicación autenticadora.
    /// </summary>
    /// <param name="solicitud">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió.</returns>
    [HttpPost("telefono/codigo")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<DestinoRespuesta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EnviarCodigoTelefono(SolicitudCodigoTelefono solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.EnviarCodigoTelefonoAsync(UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica el celular con el código recibido.</summary>
    /// <param name="solicitud">Código de 6 dígitos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si el celular quedó verificado.</returns>
    [HttpPost("telefono/verificar")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerificarTelefono(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.VerificarTelefonoAsync(UsuarioActual, solicitud, cancellationToken);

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
    /// Actividad reciente de la cuenta: inicios de sesión (marcando los de un equipo nuevo), intentos fallidos,
    /// bloqueos y cambios de seguridad, del más reciente al más antiguo.
    /// </summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Los últimos eventos.</returns>
    [HttpGet("actividad")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<EventoSeguridad>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Actividad(CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.ActividadAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Vuelve a confirmar la contraseña (y el código, con verificación en dos pasos) antes de una acción crítica.
    /// Devuelve un token de acceso de la misma sesión y empresa que habilita esas acciones por unos minutos. Una
    /// contraseña o código incorrecto responde 400 por campo y suma al bloqueo progresivo; con la cuenta bloqueada,
    /// 423.
    /// </summary>
    /// <param name="solicitud">Contraseña y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token nuevo y su vencimiento.</returns>
    [HttpPost("reautenticar")]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<TokenReautenticado>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Reautenticar(SolicitudReautenticacion solicitud, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(ClaimsSesion.Sesion)?.Value, out var sesion))
        {
            var expired = ApiResponse<TokenReautenticado>.AuthenticationFailure(ErrorAutenticacion.SesionInvalida);
            return StatusCode(expired.HttpStatusCode, expired);
        }

        var empresa = Guid.TryParse(User.FindFirst(ClaimsSesion.Empresa)?.Value, out var empresaId) ? empresaId : (Guid?)null;
        var resultado = await autenticacion.ReautenticarAsync(UsuarioActual, sesion, empresa, solicitud, cancellationToken);
        if (resultado.Status)
        {
            return Ok(resultado);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }
}