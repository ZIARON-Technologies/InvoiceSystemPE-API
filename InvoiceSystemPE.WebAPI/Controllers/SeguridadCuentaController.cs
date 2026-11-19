using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers
{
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
        [ProducesResponseType<EstadoSeguridad>(StatusCodes.Status200OK)]
        public async Task<IActionResult> Estado(CancellationToken cancellationToken)
        {
            return Responder(await seguridad.ObtenerEstadoAsync(UsuarioActual, cancellationToken), Ok);
        }

        /// <summary>
        /// Empieza a activar la verificación en dos pasos: genera una clave nueva (guardada cifrada y pendiente de
        /// confirmar) y devuelve la URI <c>otpauth://</c>, el código QR ya dibujado (PNG en data URI, generado en el
        /// servidor) y la clave para escribirla a mano. Responde 409 si ya está activa.
        /// </summary>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [HttpPost("mfa/iniciar")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<ConfiguracionMfa>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> IniciarMfa(CancellationToken cancellationToken)
        {
            return Responder(await seguridad.IniciarConfiguracionAsync(UsuarioActual, cancellationToken), Ok);
        }

        /// <summary>
        /// Activa la verificación en dos pasos si el primer código de la aplicación es correcto. Devuelve los códigos
        /// de recuperación una sola vez: la API guarda solo su hash.
        /// </summary>
        /// <param name="solicitud">Código de seis dígitos que muestra la aplicación.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [HttpPost("mfa/confirmar")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<CodigosRecuperacionGenerados>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ConfirmarMfa(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.ConfirmarConfiguracionAsync(UsuarioActual, solicitud, cancellationToken), Ok);
        }

        /// <summary>
        /// Genera códigos de recuperación nuevos (los anteriores dejan de servir). Pide un código vigente de la
        /// aplicación. Se muestran una sola vez.
        /// </summary>
        /// <param name="solicitud">Código de seis dígitos que muestra la aplicación.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [HttpPost("mfa/codigos-recuperacion")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType<CodigosRecuperacionGenerados>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegenerarCodigos(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.RegenerarCodigosAsync(UsuarioActual, solicitud, cancellationToken), Ok);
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
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DesactivarMfa(SolicitudDesactivarMfa solicitud, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.DesactivarAsync(UsuarioActual, solicitud, cancellationToken), _ => NoContent());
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
        [ProducesResponseType<string>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> EnviarCodigoTelefono(SolicitudCodigoTelefono solicitud, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.EnviarCodigoTelefonoAsync(UsuarioActual, solicitud, cancellationToken), destino => Ok(new { destino }));
        }

        /// <summary>Verifica el celular con el código recibido.</summary>
        /// <param name="solicitud">Código de 6 dígitos.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>204 si el celular quedó verificado.</returns>
        [HttpPost("telefono/verificar")]
        [EnableRateLimiting(Program.LimiteAutenticacion)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> VerificarTelefono(SolicitudCodigoMfa solicitud, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.VerificarTelefonoAsync(UsuarioActual, solicitud, cancellationToken), _ => NoContent());
        }

        /// <summary>
        /// Actividad reciente de la cuenta: inicios de sesión (marcando los de un equipo nuevo), intentos fallidos,
        /// bloqueos y cambios de seguridad, del más reciente al más antiguo.
        /// </summary>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>Los últimos eventos.</returns>
        [HttpGet("actividad")]
        [ProducesResponseType<IReadOnlyList<EventoSeguridad>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> Actividad(CancellationToken cancellationToken)
        {
            return Responder(await seguridad.ActividadAsync(UsuarioActual, cancellationToken), Ok);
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
        [ProducesResponseType<TokenReautenticado>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
        public async Task<IActionResult> Reautenticar(SolicitudReautenticacion solicitud, CancellationToken cancellationToken)
        {
            if (!Guid.TryParse(User.FindFirst(ClaimsSesion.Sesion)?.Value, out var sesion))
            {
                return Unauthorized();
            }

            var empresa = Guid.TryParse(User.FindFirst(ClaimsSesion.Empresa)?.Value, out var empresaId) ? empresaId : (Guid?)null;
            var resultado = await autenticacion.ReautenticarAsync(UsuarioActual, sesion, empresa, solicitud, cancellationToken);
            if (resultado.Exito)
            {
                return Ok(new TokenReautenticado(resultado.Valor.Token, resultado.Valor.Expira));
            }

            if (resultado.BloqueadoHasta is not null)
            {
                return StatusCode(StatusCodes.Status423Locked, new ProblemDetails
                {
                    Status = StatusCodes.Status423Locked,
                    Title = "Por seguridad bloqueamos el acceso tras varios intentos fallidos. Espera unos minutos o recupera tu contraseña."
                });
            }

            return resultado.Error switch
            {
                ErrorAutenticacion.SegundoFactorInvalido => ValidationProblem(Campo("codigo", "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.")),
                ErrorAutenticacion.CredencialesInvalidas => ValidationProblem(Campo("clave", "La contraseña no es correcta.")),
                _ => Unauthorized()
            };
        }

        private static Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary Campo(string campo, string mensaje)
        {
            var estado = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
            estado.AddModelError(campo, mensaje);
            return estado;
        }
    }

    /// <summary>Token de acceso emitido tras confirmar la contraseña.</summary>
    /// <param name="AccessToken">Token de acceso (JWT) con la marca de reautenticación.</param>
    /// <param name="AccessTokenExpira">Vencimiento del token (UTC).</param>
    public sealed record TokenReautenticado(string AccessToken, DateTime AccessTokenExpira);
}