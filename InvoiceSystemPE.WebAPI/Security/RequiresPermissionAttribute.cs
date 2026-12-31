using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Exige sesión, una empresa activa y el permiso indicado en ella (claims <c>permiso</c> del token).
/// Con varios permisos en el mismo atributo basta tener uno; varios atributos se exigen todos.
/// Sin permiso responde 403 con un mensaje claro.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiresPermissionAttribute(params string[] permissions) : Attribute, IAuthorizationFilter
{
    /// <summary>
    /// Permisos aceptados (basta uno).
    /// </summary>
    public IReadOnlyList<string> Permissions { get; } = permissions;

    /// <param name="context">Valor de entrada 'context'.</param>
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var company = context.HttpContext.RequestServices.GetRequiredService<ICurrentCompany>();
        if (company.CompanyId is null)
        {
            context.Result = Forbidden(AppResponseMessages.Error.CompanyRequired, AppResponseCodes.Messages.Error.CompanyRequired);
            return;
        }

        if (!Permissions.Any(user.HasPermission))
        {
            context.Result = Forbidden(AppResponseMessages.AccessMessages.Message006, AppResponseCodes.Messages.AccessMessages.Message006);
        }
    }

    /// <summary>Respuesta 403 con el mensaje y su código (la misma que da el atributo).</summary>
    /// <param name="title">Mensaje para el usuario.</param>
    /// <param name="messageCode">Código estable del mensaje.</param>
    /// <returns>La respuesta 403.</returns>
    internal static ObjectResult Forbidden(string title, string messageCode)
    {
        return new(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = title, Extensions = { ["messageCode"] = messageCode } })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
    }
}