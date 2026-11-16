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
        public sealed record SesionResponse(string AccessToken, DateTime ExpiraEl, UsuarioSesion Usuario, EmpresaSesion? Empresa, int TotalEmpresas);

        /// <summary>
        /// Código que acompaña al 401 cuando la sesión se cerró porque el usuario entró desde otro navegador o
        /// dispositivo (extensión <c>codigo</c> del ProblemDetails). Lo usa también <c>SesionActivaMiddleware</c>.
        /// </summary>
        public const string CodigoSesionReemplazada = "sesion-reemplazada";

        /// <summary>Mensaje para quien se quedó sin sesión porque entró desde otro lado.</summary>
        public const string MensajeSesionReemplazada =
            "Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.";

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

        /// <summary>
        /// Inicia sesión. Cierra las sesiones abiertas en otros navegadores (sesión única). Con una sola empresa entra
        /// con ella; con varias, la sesión empieza sin empresa hasta que el usuario elija.
        /// </summary>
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

        /// <summary>Cierra la sesión actual y elimina la cookie de refresco.</summary>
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
                return StatusCode(estadoExito, new SesionResponse(sesion.AccessToken, sesion.AccessTokenExpira, sesion.Usuario, sesion.Empresa, sesion.TotalEmpresas));
            }

            if (resultado.Error is ErrorAutenticacion.SesionInvalida or ErrorAutenticacion.SesionReemplazada or ErrorAutenticacion.CuentaInactiva)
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
                ErrorAutenticacion.SesionReemplazada => SesionReemplazada(),
                _ => Problema(StatusCodes.Status401Unauthorized, "Tu sesión venció. Vuelve a iniciar sesión.")
            };
        }

        private ObjectResult SesionReemplazada()
        {
            var problema = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = MensajeSesionReemplazada };
            problema.Extensions["codigo"] = CodigoSesionReemplazada;
            return StatusCode(StatusCodes.Status401Unauthorized, problema);
        }

        private ObjectResult Problema(int estado, string titulo) =>
            StatusCode(estado, new ProblemDetails { Status = estado, Title = titulo });

        private static int MinutosRestantes(DateTime? hasta) =>
            hasta is null ? 15 : Math.Max(1, (int)Math.Ceiling((hasta.Value - DateTime.UtcNow).TotalMinutes));
    }
}