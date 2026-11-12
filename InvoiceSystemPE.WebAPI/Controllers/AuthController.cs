using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.MiPerfil;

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
        public sealed record RegistroRequest(string? Nombres, string? Apellidos, string? Correo, string? Clave);
        public sealed record InicioSesionRequest(string? Correo, string? Clave);
        public sealed record CambiarEmpresaRequest(Guid IdPublico);
        public sealed record RecuperarClaveRequest(string? Correo);

        /// <summary>Respuesta con la sesión abierta (sin el token de refresco, que va en la cookie).</summary>
        public sealed record SesionResponse(string AccessToken, DateTime ExpiraEl, UsuarioSesion Usuario, EmpresaSesion? Empresa);

        /// <summary>Crea la cuenta y abre la sesión.</summary>
        [AllowAnonymous]
        [HttpPost("registro")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<SesionResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Registrar(RegistroRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.RegistrarAsync(
                new SolicitudRegistro(request.Nombres ?? "", request.Apellidos ?? "", request.Correo ?? "", request.Clave ?? ""),
                Cliente(), cancellationToken);
            return Responder(resultado, StatusCodes.Status201Created);
        }

        [AllowAnonymous]
        [HttpPost("iniciar-sesion")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
        public async Task<IActionResult> IniciarSesion(InicioSesionRequest request, CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(request.Correo ?? "", request.Clave ?? ""), Cliente(), cancellationToken);
            return Responder(resultado, StatusCodes.Status200OK);
        }

        /// <summary>Renueva la sesión con la cookie (al recargar la página o cuando vence el token de acceso).</summary>
        [AllowAnonymous]
        [HttpPost("renovar")]
        [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Renovar(CancellationToken cancellationToken)
        {
            var resultado = await autenticacion.RenovarAsync(CookieRefresco.Leer(Request), Cliente(), cancellationToken);
            return Responder(resultado, StatusCodes.Status200OK);
        }

        [AllowAnonymous]
        [HttpPost("cerrar-sesion")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> CerrarSesion(CancellationToken cancellationToken)
        {
            await autenticacion.CerrarSesionAsync(CookieRefresco.Leer(Request), cancellationToken);
            CookieRefresco.Borrar(Response);
            return NoContent();
        }

        /// <summary>Pasa la sesión a otra empresa del usuario.</summary>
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
        [Authorize]
        [HttpPost("cambiar-clave")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CambiarClave(CambioClave cambio, CancellationToken cancellationToken) =>
            Responder(await perfil.CambiarClaveAsync(UsuarioActual, cambio, CookieRefresco.Leer(Request), cancellationToken), _ => NoContent());

        /// <summary>Pide el enlace para crear una contraseña nueva. Responde igual exista o no el correo.</summary>
        [AllowAnonymous]
        [HttpPost("recuperar-clave")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        public async Task<IActionResult> RecuperarClave(RecuperarClaveRequest request, CancellationToken cancellationToken)
        {
            await autenticacion.SolicitarRecuperacionAsync(request.Correo, cancellationToken);
            return Accepted();
        }

        private ClienteSesion Cliente() =>
            new(HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

        private IActionResult Responder(ResultadoAutenticacion<Sesion> resultado, int estadoExito)
        {
            if (resultado.Valor is { } sesion)
            {
                CookieRefresco.Escribir(Response, sesion.TokenRefresco, sesion.TokenRefrescoExpira);
                return StatusCode(estadoExito, new SesionResponse(sesion.AccessToken, sesion.AccessTokenExpira, sesion.Usuario, sesion.Empresa));
            }

            if (resultado.Error is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.CuentaInactiva)
            {
                CookieRefresco.Borrar(Response);
            }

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
                ErrorAutenticacion.CuentaInactiva => Problema(StatusCodes.Status403Forbidden, "Esta cuenta está desactivada. Comunícate con soporte."),
                ErrorAutenticacion.EmpresaNoPermitida => Problema(StatusCodes.Status403Forbidden, "No tienes acceso a esa empresa."),
                _ => Problema(StatusCodes.Status401Unauthorized, "Tu sesión venció. Vuelve a iniciar sesión.")
            };
        }

        private ObjectResult Problema(int estado, string titulo) =>
            StatusCode(estado, new ProblemDetails { Status = estado, Title = titulo });

        private static int MinutosRestantes(DateTime? hasta) =>
            hasta is null ? 15 : Math.Max(1, (int)Math.Ceiling((hasta.Value - DateTime.UtcNow).TotalMinutes));
    }
}