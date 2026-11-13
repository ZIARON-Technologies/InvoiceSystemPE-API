using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        private static readonly TimeSpan Duracion = TimeSpan.FromSeconds(10);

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
                var problema = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = AuthController.MensajeSesionReemplazada };
                problema.Extensions["codigo"] = AuthController.CodigoSesionReemplazada;
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
                return;
            }

            await next(context);
        }
    }
}