using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>Exige reautenticación reciente y un permiso de plataforma vigente consultado en la base de datos.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequierePermisoPlataformaAttribute(string permiso) : Attribute, IAsyncAuthorizationFilter
{
    /// <inheritdoc />
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        await new RequiereReautenticacionAttribute().OnAuthorizationAsync(context);
        if (context.Result is not null)
        {
            return;
        }

        var usuarioId = context.HttpContext.User.UsuarioIdPublico();
        var servicios = context.HttpContext.RequestServices;
        var reloj = servicios.GetRequiredService<TimeProvider>();
        var permisos = usuarioId is null
            ? []
            : await servicios.GetRequiredService<IRepositorioPermisosPlataforma>().ListarVigentesAsync(usuarioId.Value, reloj.GetUtcNow().UtcDateTime, context.HttpContext.RequestAborted);
        if (!context.HttpContext.User.HasClaim(ClaimsSesion.ReautenticadoConMfa, "true") || !permisos.Contains(permiso, StringComparer.Ordinal))
        {
            context.Result = new ObjectResult(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = AppResponseMessages.Error.PlatformPermissionDenied, Extensions = { ["messageCode"] = AppResponseCodes.Messages.Error.PlatformPermissionDenied } }) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}