using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Globalization;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Acción crítica (credenciales SUNAT, accesos de usuarios, perfiles, API keys): exige que el usuario haya vuelto a
/// confirmar su contraseña hace pocos minutos (<see cref="AccountSecurityOptions.ReauthenticationMinutes"/>). Si no,
/// responde 403 con el código <see cref="Code"/> y no ejecuta nada; el frontend pide la contraseña, llama a
/// <c>POST api/perfil/seguridad/reautenticar</c> y repite la acción con el token nuevo.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiresReauthenticationAttribute : Attribute, IAsyncAuthorizationFilter
{
    /// <summary>Código del error para el frontend.</summary>
    public const string Code = AppResponseCodes.ReauthenticationRequired;

    /// <summary>
    /// Comprueba la autorización antes de ejecutar la acción y la corta si no se cumple.
    /// </summary>
    /// <param name="context">Contexto de autorización.</param>
    /// <returns>Una tarea que termina al decidir.</returns>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true || context.Result is not null)
        {
            return;
        }

        var options = http.RequestServices.GetRequiredService<AccountSecurityOptions>();
        var now = http.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var recent = long.TryParse(http.User.FindFirst(SessionClaims.Reauthenticated)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
            && DateTimeOffset.FromUnixTimeSeconds(seconds) is var moment
            && moment <= now.AddMinutes(1)
            && now - moment <= TimeSpan.FromMinutes(options.ReauthenticationMinutes);
        if (recent)
        {
            return;
        }

        var userId = http.User.UserPublicId();
        var user = userId is { } id
            ? await http.RequestServices.GetRequiredService<IUserRepository>().GetByPublicIdAsync(id, http.RequestAborted)
            : null;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = AppResponseMessages.HttpErrors.Message008
        };
        problem.Extensions["code"] = Code;
        problem.Extensions["messageCode"] = AppResponseCodes.Messages.HttpErrors.Message008;
        problem.Extensions["requiresCode"] = user?.MfaEnabled == true;
        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
    }
}