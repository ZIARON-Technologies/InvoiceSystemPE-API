using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.WebAPI.Public.Security;

/// <summary>Autenticación de integradores con <c>X-Api-Key</c>. La clave completa nunca se guarda ni se registra.</summary>
public sealed partial class ApiKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AppDbContext db, IPasswordHasher hasher, ISubscriptionService subscriptions,
    ICurrentCompanyControl currentCompany) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{

    /// <summary>
    /// Define el valor constante Esquema.
    /// </summary>
    public const string Schema = "ApiKey";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
#pragma warning restore S3776
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var values) || string.IsNullOrWhiteSpace(values))
        {
            return AuthenticateResult.NoResult();
        }
        if (values.Count != 1 || values[0].Length > 256)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message001);
        }
        var password = values.ToString().Trim();
        var parts = password.Split('_', 4, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4 || parts[0] != "isp" || (parts[1] != "test" && parts[1] != "live") || !ValidPrefix().IsMatch(parts[2]))
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message001);
        }
        var environment = parts[1] == "live" ? ApiKeyEnvironment.Production : ApiKeyEnvironment.Test;
        var candidates = await db.ApiKeys.Where(k => k.Prefix == parts[2] && k.Environment == environment && !k.Revoked).ToListAsync(Context.RequestAborted);
        var apiKey = candidates.FirstOrDefault(k => hasher.Verify(k.KeyHash, password));
        if (apiKey is null || apiKey.Expires is { } expires && expires <= DateTime.UtcNow)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message002);
        }
        if (apiKey.CompanyId is not { } companyId)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message003);
        }

        // Una clave de prueba nunca debe alcanzar el ambiente de producción de la empresa, ni viceversa.
        var company = await db.Companies.IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.Id == companyId && e.AccountId == apiKey.AccountId)
            .Select(e => new { e.Active, ActiveAccount = e.Account.Active, e.Environment })
            .FirstOrDefaultAsync(Context.RequestAborted);
        if (company is null || !company.Active || !company.ActiveAccount
            || (environment == ApiKeyEnvironment.Test && company.Environment != SunatEnvironment.Beta)
            || (environment == ApiKeyEnvironment.Production && company.Environment != SunatEnvironment.Production))
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message004);
        }

        var allowed = await subscriptions.CanUseApiAsync(companyId, Context.RequestAborted);
        if (!allowed.Status)
        {
            return AuthenticateResult.Fail(allowed.Message);
        }
        var useInstant = DateTime.UtcNow;
        var sunatEnvironment = environment == ApiKeyEnvironment.Test ? SunatEnvironment.Beta : SunatEnvironment.Production;
        var current = db.ApiKeys.Where(k => k.Id == apiKey.Id && !k.Revoked && k.KeyHash == apiKey.KeyHash && k.Environment == environment
            && k.AccountId == apiKey.AccountId && k.CompanyId == companyId && k.AllowsQuery == apiKey.AllowsQuery && k.AllowsIssuance == apiKey.AllowsIssuance
            && (k.Expires == null || k.Expires > useInstant) && k.Company.Active && k.Company.Account.Active && k.Company.Environment == sunatEnvironment);
        if (db.Database.IsRelational())
        {
            if (await current.ExecuteUpdateAsync(x => x.SetProperty(k => k.LastUsedAt, useInstant), Context.RequestAborted) != 1)
            {
                return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message005);
            }
        }
        else
        {
            if (!await current.AnyAsync(Context.RequestAborted))
            {
                return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message005);
            }

            apiKey.LastUsedAt = useInstant;
            await db.SaveChangesAsync(Context.RequestAborted);
        }
        currentCompany.Set(companyId);
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, $"apikey:{apiKey.Id}"), new Claim("company", companyId.ToString())], Schema);
        if (apiKey.AllowsQuery)
        {
            identity.AddClaim(new Claim(PublicApiPermissions.Claim, PublicApiPermissions.Query));
        }

        if (apiKey.AllowsIssuance)
        {
            identity.AddClaim(new Claim(PublicApiPermissions.Claim, PublicApiPermissions.Issuance));
        }

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Schema));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[A-Za-z0-9]{6,20}$")] private static partial Regex ValidPrefix();
}