using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Demo;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Registro, inicio y cierre de sesión. El token de acceso va en la respuesta (el frontend lo guarda solo en
    /// memoria); el de refresco, en una cookie HttpOnly.
    /// </summary>
    [Route("api/auth")]
    public class AuthController(IAutenticacionService autenticacion, IMiPerfilService perfil) : ApiController
    {

        /// <summary>
        /// Código que acompaña al 401 cuando la sesión se cerró porque el usuario entró desde otro navegador o
        /// dispositivo (extensión <c>codigo</c> del ProblemDetails). Lo usa también <c>SesionActivaMiddleware</c>.
        /// </summary>
        public const string CodigoSesionReemplazada = "sesion-reemplazada";

        /// <summary>
        /// Código que acompaña al 401 cuando el desafío del segundo paso venció o agotó sus intentos: el frontend
        /// vuelve a pedir la contraseña.
        /// </summary>
        public const string CodigoDesafioVencido = "desafio-vencido";

        /// <summary>
        /// Mensaje para quien se quedó sin sesión porque entró desde otro lado.
        /// </summary>
        public const string MensajeSesionReemplazada =
            "Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.";

        public sealed record RegistroRequest(string Nombres, string Apellidos, string Correo, string Clave);

        public sealed record InicioSesionRequest(string Correo, string Clave);

        public sealed record CambiarEmpresaRequest(Guid IdPublico);

        public sealed record RecuperarClaveRequest(string Correo);

        public sealed record ReenviarConfirmacionRequest(string Correo);

        public sealed record ConfirmarCorreoRequest(string Token);

        public sealed record RestablecerClaveRequest(string Token, string ClaveNueva);

        /// <summary>Segundo paso del inicio de sesión con verificación en dos pasos.</summary>
        /// <param name="Desafio">Desafío recibido en la respuesta de <c>iniciar-sesion</c>.</param>
        /// <param name="Codigo">Seis dígitos de la aplicación autenticadora o un código de recuperación (<c>ABCDE-FGHJK</c>).</param>
        public sealed record SegundoFactorRequest(Guid Desafio, string Codigo);

        /// <summary>Pedido de un código de recuperación por correo.</summary>
        /// <param name="Correo">Correo de la cuenta.</param>
        public sealed record CodigoRecuperacionRequest(string Correo);

        /// <summary>Restablecer la contraseña con el código recibido por correo.</summary>
        /// <param name="Correo">Correo de la cuenta.</param>
        /// <param name="Codigo">Código de seis dígitos recibido por correo.</param>
        /// <param name="ClaveNueva">Contraseña nueva.</param>
        public sealed record RestablecerConCodigoRequest(string Correo, string Codigo, string ClaveNueva);

        /// <summary>
        /// Respuesta de <c>iniciar-sesion</c> cuando la cuenta tiene verificación en dos pasos: todavía no hay sesión.
        /// </summary>
        /// <param name="RequiereSegundoFactor">Siempre <see langword="true"/>: el panel debe pedir el código.</param>
        /// <param name="Desafio">Identificador temporal para enviar a <c>segundo-factor</c>.</param>
        /// <param name="ExpiraEl">Vencimiento UTC del desafío.</param>
        /// <param name="TelefonoEnmascarado">Celular verificado de respaldo (últimos dígitos), o null.</param>
        /// <param name="CanalesTelefono">Canales para enviar un código a ese celular (vacío si no hay respaldo).</param>
        public sealed record DesafioSegundoFactorResponse(bool RequiereSegundoFactor, Guid Desafio, DateTime ExpiraEl, string TelefonoEnmascarado, IReadOnlyList<CanalVerificacion> CanalesTelefono);

        /// <summary>Pide un código de respaldo al celular verificado durante el segundo paso.</summary>
        /// <param name="Desafio">Desafío recibido al validar la contraseña.</param>
        /// <param name="Canal">Mensaje de texto, llamada o WhatsApp.</param>
        public sealed record CodigoTelefonoDesafioRequest(Guid Desafio, CanalVerificacion Canal);

        /// <summary>Confirma el correo con el código de 6 dígitos.</summary>
        /// <param name="Correo">Correo de la cuenta.</param>
        /// <param name="Codigo">Código recibido.</param>
        public sealed record ConfirmarCorreoConCodigoRequest(string Correo, string Codigo);

        /// <summary>
        /// Código del 403 al iniciar sesión sin confirmar el correo (cuando la confirmación es obligatoria): el frontend
        /// ofrece confirmarlo con un código.
        /// </summary>
        public const string CodigoCorreoSinConfirmar = "correo-sin-confirmar";

        /// <summary>
        /// Respuesta con la sesión abierta (sin el token de refresco, que va en la cookie). Si
        /// <paramref name="TotalEmpresas"/> es mayor que 1 y <paramref name="Empresa"/> es null, el usuario debe elegir
        /// con qué empresa trabajar (POST /api/auth/empresa).
        /// </summary>
        /// <param name="AccessToken">Token de acceso (JWT); el frontend lo guarda solo en memoria.</param>
        /// <param name="ExpiraEl">Vencimiento del token de acceso (UTC).</param>
        /// <param name="Usuario">Datos del usuario.</param>
        /// <param name="Empresa">Empresa activa, su perfil y sus permisos; null si aún no eligió o no tiene ninguna.</param>
        /// <param name="TotalEmpresas">Empresas a las que el usuario tiene acceso.</param>
        public sealed record SesionResponse(string AccessToken, DateTime ExpiraEl, UsuarioSesion Usuario, EmpresaSesion Empresa, int TotalEmpresas);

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
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Registrar(RegistroRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.RegistrarAsync(
                new SolicitudRegistro(request.Nombres ?? "", request.Apellidos ?? "", request.Correo ?? "", request.Clave ?? ""), cancellationToken);

            return resultado.Exito ? StatusCode(StatusCodes.Status201Created) : ResponderError(resultado);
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
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<DesafioSegundoFactorResponse>(StatusCodes.Status202Accepted)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
        public async Task<IActionResult> IniciarSesion(InicioSesionRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(request.Correo ?? "", request.Clave ?? ""), Cliente(), cancellationToken);

            return Responder(resultado, StatusCodes.Status200OK);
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
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
        public async Task<IActionResult> SegundoFactor(SegundoFactorRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(request.Desafio, request.Codigo ?? ""), Cliente(), cancellationToken);

            return Responder(resultado, StatusCodes.Status200OK);
        }

        /// <summary>
        /// Renueva la sesión con la cookie (al recargar la página o cuando vence el token de acceso).
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [AllowAnonymous]
        [HttpPost("renovar")]
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Renovar(CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.RenovarAsync(CookieRefresco.Leer(Request), Cliente(), cancellationToken);

            return Responder(resultado, StatusCodes.Status200OK);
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
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CambiarEmpresa(CambiarEmpresaRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.CambiarEmpresaAsync(CookieRefresco.Leer(Request), request.IdPublico, Cliente(), cancellationToken);

            return Responder(resultado, StatusCodes.Status200OK);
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
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CambiarClave(CambioClave cambio, CancellationToken cancellationToken)
        {
            return Responder(await perfil.CambiarClaveAsync(UsuarioActual, cambio, CookieRefresco.Leer(Request), cancellationToken), _ => NoContent());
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
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> RecuperarClave(RecuperarClaveRequest request, CancellationToken cancellationToken)
        {
            await autenticacion.SolicitarRecuperacionAsync(request.Correo, cancellationToken);

            return Accepted();
        }

        /// <summary>Solicita otro enlace para confirmar el correo. La respuesta no revela el estado de la cuenta.</summary>
        /// <summary>
        /// Envía por correo un código de seis dígitos para restablecer la contraseña (alternativa al enlace). Siempre
        /// responde 202, exista o no el correo. Sin proveedor de correo configurado no se envía nada.
        /// </summary>
        /// <param name="request">Correo de la cuenta.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [AllowAnonymous]
        [HttpPost("recuperar-clave/codigo")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> RecuperarClaveConCodigo(CodigoRecuperacionRequest request, CancellationToken cancellationToken)
        {
            await autenticacion.SolicitarCodigoRecuperacionAsync(request.Correo, cancellationToken);

            return Accepted();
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
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RestablecerClaveConCodigo(RestablecerConCodigoRequest request, CancellationToken cancellationToken)
        {
            return Responder(await autenticacion.RestablecerClaveConCodigoAsync(request.Correo, request.Codigo, request.ClaveNueva, cancellationToken), _ => NoContent());
        }

        [AllowAnonymous]
        [HttpPost("reenviar-confirmacion")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> ReenviarConfirmacion(ReenviarConfirmacionRequest request, CancellationToken cancellationToken)
        {
            await autenticacion.SolicitarConfirmacionCorreoAsync(request.Correo, cancellationToken);

            return Accepted();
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
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> ReenviarConfirmacionConCodigo(ReenviarConfirmacionRequest request, CancellationToken cancellationToken)
        {
            await autenticacion.SolicitarCodigoConfirmacionAsync(request.Correo, cancellationToken);

            return Accepted();
        }

        /// <summary>Confirma el correo con el código de 6 dígitos (vence y admite pocos intentos).</summary>
        /// <param name="request">Correo y código.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>204 si quedó confirmado; 400 con un mensaje neutro si el código no sirve.</returns>
        [AllowAnonymous]
        [HttpPost("confirmar-correo/codigo")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ConfirmarCorreoConCodigo(ConfirmarCorreoConCodigoRequest request, CancellationToken cancellationToken)
        {
            return Responder(await autenticacion.ConfirmarCorreoConCodigoAsync(request.Correo, request.Codigo, cancellationToken), _ => NoContent());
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
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CodigoTelefonoDesafio(CodigoTelefonoDesafioRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.EnviarCodigoTelefonoDesafioAsync(new SolicitudCodigoTelefonoDesafio(request.Desafio, request.Canal), cancellationToken);
            return resultado.Exito ? Ok(new { destino = resultado.Valor }) : ResponderError(resultado);
        }

        /// <summary>Indica si la demo sin registro está disponible y cuántas horas dura.</summary>
        /// <param name="opcionesDemo">Opciones de la demo.</param>
        /// <returns>Disponibilidad de la demo.</returns>
        [AllowAnonymous]
        [HttpGet("demo")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult EstadoDemo([FromServices] OpcionesDemo opcionesDemo)
        {
            return Ok(new { habilitada = opcionesDemo.Habilitada, horasVigencia = opcionesDemo.HorasVigencia });
        }

        /// <summary>
        /// Entra a la demo sin registro: crea una cuenta y una empresa ficticias solo para este visitante (en ambiente
        /// beta, con series, productos y un cliente de ejemplo) y abre su sesión. Vence a las
        /// <c>Demo:HorasVigencia</c> horas. 404 si la demo está apagada.
        /// </summary>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>La sesión del visitante (cookie de refresco incluida).</returns>
        [AllowAnonymous]
        [HttpPost("demo")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> IniciarDemo(CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.IniciarDemoAsync(Cliente(), cancellationToken);
            if (!resultado.Exito)
            {
                return Responder(resultado, Ok);
            }

            var sesion = resultado.Valor;
            CookieRefresco.Escribir(Response, sesion.TokenRefresco, sesion.TokenRefrescoExpira);
            return Ok(new SesionResponse(sesion.AccessToken, sesion.AccessTokenExpira, sesion.Usuario, sesion.Empresa, sesion.TotalEmpresas));
        }

        /// <summary>Confirma la cuenta mediante un enlace de un solo uso enviado al correo registrado.</summary>
        [AllowAnonymous]
        [HttpPost("confirmar-correo")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ConfirmarCorreo(ConfirmarCorreoRequest request, CancellationToken cancellationToken)
        {
            return Responder(await autenticacion.ConfirmarCorreoAsync(request.Token, cancellationToken), _ => NoContent());
        }

        /// <summary>Define una contraseña nueva mediante un enlace de recuperación de un solo uso.</summary>
        [AllowAnonymous]
        [HttpPost("restablecer-clave")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RestablecerClave(RestablecerClaveRequest request, CancellationToken cancellationToken)
        {
            return Responder(await autenticacion.RestablecerClaveAsync(request.Token, request.ClaveNueva, cancellationToken), _ => NoContent());
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        private ClienteSesion Cliente()
        {
            return new(HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="resultado">Valor de entrada 'resultado'.</param>
        /// <param name="estadoExito">Valor de entrada 'estadoExito'.</param>
        /// <returns>El resultado de la operación.</returns>
        private IActionResult Responder(ResultadoAutenticacion<Sesion> resultado, int estadoExito)
        {
            if (resultado.Desafio is { } desafio)
            {
                // Contraseña correcta con MFA activo: no se escribe la cookie ni se entrega un token de acceso.
                return StatusCode(StatusCodes.Status202Accepted, new DesafioSegundoFactorResponse(true, desafio.Desafio, desafio.Expira, desafio.TelefonoEnmascarado, desafio.CanalesTelefono ?? []));
            }

            if (resultado.Valor is { } sesion)
            {
                CookieRefresco.Escribir(Response, sesion.TokenRefresco, sesion.TokenRefrescoExpira);
                return StatusCode(estadoExito, new SesionResponse(sesion.AccessToken, sesion.AccessTokenExpira, sesion.Usuario, sesion.Empresa, sesion.TotalEmpresas));
            }

            if (resultado.Error is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

            return ResponderError(resultado);
        }

        /// <summary>
        /// Convierte un resultado de autenticación fallido a la respuesta HTTP correspondiente.
        /// </summary>
        /// <typeparam name="T">Tipo de valor que habría devuelto la operación.</typeparam>
        /// <param name="resultado">Resultado fallido de la operación.</param>
        /// <returns>La respuesta HTTP de error.</returns>
        private IActionResult ResponderError<T>(ResultadoAutenticacion<T> resultado)
        {
            return resultado.Error switch
            {
                ErrorAutenticacion.DatosInvalidos => ValidationProblem(new ValidationProblemDetails(
                    resultado.Errores.ToDictionary(e => e.Key, e => new[] { e.Value }))
                {
                    Title = "Revisa los datos marcados."
                }),
                ErrorAutenticacion.CorreoRegistrado => Problema(StatusCodes.Status409Conflict, "Ese correo ya tiene una cuenta. Inicia sesión o recupera tu contraseña."),
                ErrorAutenticacion.CredencialesInvalidas => Problema(StatusCodes.Status401Unauthorized, "El correo o la contraseña no son correctos."),
                ErrorAutenticacion.CuentaBloqueada => Problema(StatusCodes.Status423Locked,
                    $"Por seguridad bloqueamos el acceso tras varios intentos fallidos. Vuelve a intentarlo en {MinutosRestantes(resultado.BloqueadoHasta)} minutos o recupera tu contraseña."),
                ErrorAutenticacion.CorreoSinConfirmar => ConCodigo(Problema(StatusCodes.Status403Forbidden, "Confirma tu correo antes de iniciar sesión. Revisa tu bandeja de entrada o pide un código."), CodigoCorreoSinConfirmar),
                ErrorAutenticacion.RespaldoNoDisponible => Problema(StatusCodes.Status409Conflict, "No pudimos enviar el código a tu celular. Usa tu aplicación o un código de recuperación."),
                ErrorAutenticacion.CuentaInactiva => Problema(StatusCodes.Status403Forbidden, "Esta cuenta está desactivada. Comunícate con soporte."),
                ErrorAutenticacion.EmpresaNoPermitida => Problema(StatusCodes.Status403Forbidden, "No tienes acceso a esa empresa."),
                ErrorAutenticacion.SesionReemplazada => SesionReemplazada(),
                ErrorAutenticacion.SegundoFactorInvalido => Problema(StatusCodes.Status401Unauthorized, "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación."),
                ErrorAutenticacion.DesafioVencido => DesafioVencido(),
                _ => Problema(StatusCodes.Status401Unauthorized, "Tu sesión venció. Vuelve a iniciar sesión.")
            };
        }

        /// <summary>Agrega el código de error a un ProblemDetails.</summary>
        /// <param name="resultado">Respuesta con ProblemDetails.</param>
        /// <param name="codigo">Código para el frontend.</param>
        /// <returns>La misma respuesta.</returns>
        private static IActionResult ConCodigo(IActionResult resultado, string codigo)
        {
            if (resultado is ObjectResult { Value: ProblemDetails problema })
            {
                problema.Extensions["codigo"] = codigo;
            }

            return resultado;
        }

        /// <summary>
        /// 401 con el código <see cref="CodigoDesafioVencido"/>.
        /// </summary>
        /// <returns>El ProblemDetails del desafío vencido.</returns>
        private ObjectResult DesafioVencido()
        {
            var problema = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "La verificación venció o se agotaron los intentos. Vuelve a iniciar sesión." };
            problema.Extensions["codigo"] = CodigoDesafioVencido;

            return StatusCode(StatusCodes.Status401Unauthorized, problema);
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        private ObjectResult SesionReemplazada()
        {
            var problema = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = MensajeSesionReemplazada };
            problema.Extensions["codigo"] = CodigoSesionReemplazada;

            return StatusCode(StatusCodes.Status401Unauthorized, problema);
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="estado">Valor de entrada 'estado'.</param>
        /// <param name="titulo">Valor de entrada 'titulo'.</param>
        /// <returns>El resultado de la operación.</returns>
        private ObjectResult Problema(int estado, string titulo)
        {
            return StatusCode(estado, new ProblemDetails { Status = estado, Title = titulo });
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="hasta">Valor de entrada 'hasta'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static int MinutosRestantes(DateTime? hasta)
        {
            return hasta is null ? 15 : Math.Max(1, (int)Math.Ceiling((hasta.Value - DateTime.UtcNow).TotalMinutes));
        }
    }
}