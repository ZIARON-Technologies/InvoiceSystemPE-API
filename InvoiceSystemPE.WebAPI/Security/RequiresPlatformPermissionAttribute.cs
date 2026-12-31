using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>Exige reautenticación reciente y un permiso de plataforma vigente consultado en la base de datos.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiresPlatformPermissionAttribute(string permission) : Attribute, IAsyncAuthorizationFilter
{
    /// <summary>
    /// Comprueba la autorización antes de ejecutar la acción y la corta si no se cumple.
    /// </summary>
    /// <param name="context">Contexto de autorización.</param>
    /// <returns>Una tarea que termina al decidir.</returns>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        await new RequiresReauthenticationAttribute().OnAuthorizationAsync(context);
        if (context.Result is not null)
        {
            return;
        }

        var userId = context.HttpContext.User.UserPublicId();
        var services = context.HttpContext.RequestServices;
        var clock = services.GetRequiredService<TimeProvider>();
        var permissions = userId is null
            ? []
            : await services.GetRequiredService<IPlatformPermissionRepository>().ListCurrentAsync(userId.Value, clock.GetUtcNow().UtcDateTime, context.HttpContext.RequestAborted);
        if (!context.HttpContext.User.HasClaim(SessionClaims.ReauthenticatedWithMfa, "true") || !permissions.Contains(permission, StringComparer.Ordinal))
        {
            context.Result = new ObjectResult(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = AppResponseMessages.Error.PlatformPermissionDenied, Extensions = { ["messageCode"] = AppResponseCodes.Messages.Error.PlatformPermissionDenied } }) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}