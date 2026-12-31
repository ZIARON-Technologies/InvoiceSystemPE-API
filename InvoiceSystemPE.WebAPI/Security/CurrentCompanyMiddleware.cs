using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Security;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Toma la empresa del token de acceso y la fija como empresa activa de la petición (filtro de
/// <c>AppDbContext</c>). Antes comprueba que el usuario siga teniendo acceso en cada solicitud.
/// <para>
/// Varias pestañas: el frontend manda en <see cref="CompanyHeader"/> la empresa que muestra la pantalla. Si no
/// es la del token (se cambió de empresa en otra pestaña), responde 409 con <c>codigo = "company-changed"</c> y
/// no ejecuta nada: así una venta nunca se registra en otra empresa.
/// </para>
/// </summary>
public class CurrentCompanyMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Cabecera con el PublicId de la empresa que ve el usuario en pantalla.
    /// </summary>
    public const string CompanyHeader = "X-Company";

    /// <summary>
    /// Código del 409 cuando la empresa de la pantalla no es la de la sesión.
    /// </summary>
    public const string ChangedCompanyCode = AppResponseCodes.CompanyChangedError;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <param name="currentCompany">Valor de entrada 'currentCompany'.</param>
    /// <param name="userRepository">Valor de entrada 'userRepository'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context, ICurrentCompanyControl currentCompany, IUserRepository userRepository)
    {
        var claimUser = context.User.FindFirst(SessionClaims.User)?.Value;
        var claimCompany = context.User.FindFirst(SessionClaims.Company)?.Value;

        if (context.User.Identity?.IsAuthenticated == true
            && context.Request.Headers.TryGetValue(CompanyHeader, out var inScreen)
            && !string.Equals(inScreen.ToString(), claimCompany ?? string.Empty, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(
                new ApiResponse<object>(false, null, AppResponseMessages.Error.CompanyChanged, ChangedCompanyCode, messageCode: AppResponseCodes.Messages.Error.CompanyChanged),
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web),
                contentType: "application/json",
                cancellationToken: context.RequestAborted);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true
            && Guid.TryParse(claimUser, out var userId)
            && Guid.TryParse(claimCompany, out var companyPublicId))
        {
            var user = await userRepository.GetByPublicIdAsync(userId, context.RequestAborted);
            var access = user is { Active: true }
                ? await userRepository.GetAccessAsync(user.Id, companyPublicId, context.RequestAborted)
                : null;

            if (access is not null)
            {
                currentCompany.Set(access.CompanyId);
                foreach (var identity in context.User.Identities)
                {
                    foreach (var permission in identity.FindAll(SessionClaims.Permission).Where(c => !access.Permissions.Contains(c.Value, StringComparer.Ordinal)).ToArray())
                    {
                        identity.TryRemoveClaim(permission);
                    }
                }
            }
        }

        await next(context);
    }
}