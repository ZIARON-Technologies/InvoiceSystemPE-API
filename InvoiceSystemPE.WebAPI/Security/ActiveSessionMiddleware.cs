using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Comprueba que la sesión del token de acceso (claim <c>sid</c>) siga abierta. Si el usuario
/// inició sesión en otro navegador o cerró la sesión, el token deja de servir aunque no haya vencido y la
/// respuesta es 401 con <c>codigo = "session-replaced"</c> (el frontend muestra el aviso y vuelve al inicio
/// de sesión). La vigencia se consulta en cada petición.
/// Los endpoints públicos (<c>[AllowAnonymous]</c>) no se revisan.
/// </summary>
public class ActiveSessionMiddleware(RequestDelegate next)
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <param name="userRepository">Valor de entrada 'userRepository'.</param>
    /// <param name="clock">Valor de entrada 'clock'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context, IUserRepository userRepository, TimeProvider clock)
    {
        if (context.User.Identity?.IsAuthenticated != true
            || context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next(context);
            return;
        }

        var current = Guid.TryParse(context.User.FindFirst(SessionClaims.Session)?.Value, out var session)
            && await userRepository.CurrentSessionAsync(session, clock.GetUtcNow().UtcDateTime, context.RequestAborted);

        if (!current)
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