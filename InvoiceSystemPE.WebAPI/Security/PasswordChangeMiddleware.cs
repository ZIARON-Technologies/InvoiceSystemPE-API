using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Infrastructure.Security;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Quien entró con una contraseña temporal solo puede usar la sesión (/api/auth) y su perfil (/api/perfil)
/// hasta cambiarla; cualquier otra ruta responde 403.
/// </summary>
public class PasswordChangeMiddleware(RequestDelegate next)
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context)
    {
        var allowed = context.Request.Path.StartsWithSegments("/api/auth") || context.Request.Path.StartsWithSegments("/api/my-profile");
        if (!allowed && context.User.HasClaim(SessionClaims.ForcedCredentialChange, "true"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.ChangeTemporaryCredential, AppResponseCodes.Forbidden, messageCode: AppResponseCodes.Messages.Error.ChangeTemporaryCredential), context.RequestAborted);
            return;
        }

        await next(context);
    }
}