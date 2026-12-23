using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Respuestas;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>
/// Comprueba que la sesión del token de acceso (claim <c>sid</c>) siga abierta. Si el usuario
/// inició sesión en otro navegador o cerró la sesión, el token deja de servir aunque no haya vencido y la
/// respuesta es 401 con <c>codigo = "sesion-reemplazada"</c> (el frontend muestra el aviso y vuelve al inicio
/// de sesión). La vigencia se consulta en cada petición.
/// Los endpoints públicos (<c>[AllowAnonymous]</c>) no se revisan.
/// </summary>
public class SesionActivaMiddleware(RequestDelegate next)
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <param name="usuarios">Valor de entrada 'usuarios'.</param>
    /// <param name="reloj">Valor de entrada 'reloj'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context, IRepositorioUsuarios usuarios, TimeProvider reloj)
    {
        if (context.User.Identity?.IsAuthenticated != true
            || context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next(context);
            return;
        }

        var vigente = Guid.TryParse(context.User.FindFirst(ClaimsSesion.Sesion)?.Value, out var sesion)
            && await usuarios.SesionVigenteAsync(sesion, reloj.GetUtcNow().UtcDateTime, context.RequestAborted);

        if (!vigente)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(
                new ApiResponse<object>(false, null, AppResponseMessages.Authentication.SessionReplaced, AppResponseCodes.SessionReplacedError, messageCode: AppResponseCodes.Messages.Authentication.SessionReplaced),
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web),
                contentType: "application/json",
                cancellationToken: context.RequestAborted);
            return;
        }

        await next(context);
    }
}