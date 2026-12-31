using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Protección contra CSRF en los endpoints que usan la cookie de sesión (<c>isp_session</c>): si el navegador dice que
/// la petición viene de otro sitio (cabeceras <c>Sec-Fetch-Site</c> u <c>Origin</c>) y ese origen no es la propia API ni
/// uno de <c>Cors:AllowedOrigins</c>, responde 403 y no ejecuta nada. Complementa a la cookie <c>SameSite=Strict</c>.
/// Los clientes que no son navegadores (sin esas cabeceras) no se ven afectados.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class TrustedOriginAttribute : Attribute, IAuthorizationFilter
{
    /// <summary>Código del error para el frontend.</summary>
    public const string Code = AppResponseCodes.OriginNotAllowed;

    /// <param name="context">Valor de entrada 'context'.</param>
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var allowedSources = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()
            .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (IsTrusted(request, allowedSources))
        {
            return;
        }

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = AppResponseMessages.HttpErrors.Message007
        };
        problem.Extensions["code"] = Code;
        problem.Extensions["messageCode"] = AppResponseCodes.Messages.HttpErrors.Message007;
        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
    }

    /// <summary>
    /// Decide si la petición viene de la propia aplicación (o de un cliente que no es un navegador).
    /// </summary>
    /// <param name="request">Petición HTTP.</param>
    /// <param name="allowedSources">Orígenes de <c>Cors:AllowedOrigins</c>.</param>
    /// <returns><c>true</c> si se puede atender.</returns>
    public static bool IsTrusted(HttpRequest request, IReadOnlyCollection<string> allowedSources)
    {
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site is "same-origin" or "none")
        {
            return true;
        }

        var source = request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(source))
        {
            var own = $"{request.Scheme}://{request.Host.Value}";
            return string.Equals(source, own, StringComparison.OrdinalIgnoreCase)
                || allowedSources.Any(o => string.Equals(o.TrimEnd('/'), source, StringComparison.OrdinalIgnoreCase));
        }

        // Sin Origin: un navegador que avisa que viene de otro sitio no se atiende; un cliente sin navegador, sí.
        return site is not ("cross-site" or "same-site");
    }
}