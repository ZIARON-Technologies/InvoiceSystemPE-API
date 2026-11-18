using InvoiceSystemPE.Application.Autenticacion;
using System.Text.Json;

using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Controllers;
using InvoiceSystemPE.WebAPI.Respuestas;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Sesión única: comprueba que la sesión del token de acceso (claim <c>sid</c>) siga abierta. Si el usuario
    /// inició sesión en otro navegador o cerró la sesión, el token deja de servir aunque no haya vencido y la
    /// respuesta es 401 con <c>codigo = "sesion-reemplazada"</c> (el frontend muestra el aviso y vuelve al inicio
    /// de sesión). El resultado se guarda unos segundos para no consultar la base en cada petición.
    /// Los endpoints públicos (<c>[AllowAnonymous]</c>) no se revisan.
    /// </summary>
    public class SesionActivaMiddleware(RequestDelegate next)
    {

        /// <summary>
        /// Almacena el estado asociado a Duracion.
        /// </summary>
        private static readonly TimeSpan Duracion = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="context">Valor de entrada 'context'.</param>
        /// <param name="opciones">Valor de entrada 'opciones'.</param>
        /// <param name="usuarios">Valor de entrada 'usuarios'.</param>
        /// <param name="cache">Valor de entrada 'cache'.</param>
        /// <param name="reloj">Valor de entrada 'reloj'.</param>
        /// <returns>El resultado de la operación.</returns>
        public async Task Invoke(HttpContext context, OpcionesSesion opciones, IRepositorioUsuarios usuarios, IMemoryCache cache, TimeProvider reloj)
        {
            if (!opciones.SesionUnica
                || context.User.Identity?.IsAuthenticated != true
                || context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            {
                await next(context);
                return;
            }

            var vigente = Guid.TryParse(context.User.FindFirst(ClaimsSesion.Sesion)?.Value, out var sesion)
                && await cache.GetOrCreateAsync($"sesion:{sesion}", async entrada =>
                {
                    entrada.AbsoluteExpirationRelativeToNow = Duracion;
                    return await usuarios.SesionVigenteAsync(sesion, reloj.GetUtcNow().UtcDateTime, context.RequestAborted);
                });

            if (!vigente)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    new ApiResponse<object>(false, null, AuthController.MensajeSesionReemplazada, AuthController.CodigoSesionReemplazada),
                    options: new JsonSerializerOptions(JsonSerializerDefaults.Web),
                    contentType: "application/json");
                return;
            }

            await next(context);
        }
    }
}