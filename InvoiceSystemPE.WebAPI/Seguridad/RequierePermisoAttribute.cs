using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>
/// Exige sesión, una empresa activa y el permiso indicado en ella (claims <c>permiso</c> del token).
/// Con varios permisos en el mismo atributo basta tener uno; varios atributos se exigen todos.
/// Sin permiso responde 403 con un mensaje claro.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequierePermisoAttribute(params string[] permisos) : Attribute, IAuthorizationFilter
{
    /// <summary>
    /// Permisos aceptados (basta uno).
    /// </summary>
    public IReadOnlyList<string> Permisos { get; } = permisos;

    /// <inheritdoc />
    /// <param name="context">Valor de entrada 'context'.</param>
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var usuario = context.HttpContext.User;
        if (usuario.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var empresa = context.HttpContext.RequestServices.GetRequiredService<IEmpresaActual>();
        if (empresa.EmpresaId is null)
        {
            context.Result = Prohibido(AppResponseMessages.Error.CompanyRequired, AppResponseCodes.Messages.Error.CompanyRequired);
            return;
        }

        if (!Permisos.Any(usuario.TienePermiso))
        {
            context.Result = Prohibido(AppResponseMessages.AccessMessages.Message006, AppResponseCodes.Messages.AccessMessages.Message006);
        }
    }

    /// <summary>Respuesta 403 con el mensaje y su código (la misma que da el atributo).</summary>
    /// <param name="titulo">Mensaje para el usuario.</param>
    /// <param name="messageCode">Código estable del mensaje.</param>
    /// <returns>La respuesta 403.</returns>
    internal static ObjectResult Prohibido(string titulo, string messageCode)
    {
        return new(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = titulo, Extensions = { ["messageCode"] = messageCode } })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
    }
}