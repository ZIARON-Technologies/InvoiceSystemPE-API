using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra o revoca condiciones de renovación sin ejecutar cobros automáticos.</summary>
public sealed class RenewalAuthorizationService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IRenewalAuthorizationRepository renewalAuthorizationRepository, PaymentCardOptions options, TimeProvider clock) : IRenewalAuthorizationService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string OwnerOnlyMessage = AppResponseMessages.SharedErrors.RenewalOwnerRequired;

    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    public async Task<ApiResponse<PublishedRenewalTerms>> TermsAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await OwnAccountAsync(companyId, userId, cancellationToken) is null)
        {
            return ApiResponse<PublishedRenewalTerms>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        if (!options.PublishedRenewal())
        {
            return ApiResponse<PublishedRenewalTerms>.Conflict(AppResponseMessages.BusinessErrors.Conflict142, AppResponseCodes.Messages.BusinessErrors.Conflict142);
        }

        return ApiResponse<PublishedRenewalTerms>.Ok(new PublishedRenewalTerms(options.RenewalTermsVersion, options.RenewalTermsUrl, false, options.RenewalTermsText, options.RenewalConditionFingerprint()), AppResponseMessages.EndpointOperations.RenewalAuthorizationTerms, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationTerms);
    }

    /// <summary>Consulta las condiciones actualmente aceptadas por el titular.</summary>
    public async Task<ApiResponse<RenewalAuthorizationDetail>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<RenewalAuthorizationDetail>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        var current = await renewalAuthorizationRepository.CurrentAsync(account.Value, cancellationToken);
        if (current is not null && !EvidenceIntegrates(current))
        {
            return ApiResponse<RenewalAuthorizationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict143, AppResponseCodes.Messages.BusinessErrors.Conflict143);
        }

        return ApiResponse<RenewalAuthorizationDetail>.Ok(current is null ? null : Detail(current), AppResponseMessages.EndpointOperations.RenewalAuthorizationGet, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationGet);
    }

    /// <summary>Guarda condiciones expresas, sin efectuar ni programar un cobro.</summary>
    public async Task<ApiResponse<RenewalAuthorizationDetail>> AuthorizeAsync(int companyId, Guid userId, RenewalAuthorizationRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || !request.AcceptsTerms || request.CardId == Guid.Empty || string.IsNullOrWhiteSpace(request.PlanCode) || request.PlanCode.Length > 30 || !Enum.IsDefined(request.Cycle) || request.MaxAmount <= 0 || request.MaxAmount > 9999999999999999.99m || decimal.Round(request.MaxAmount, 2) != request.MaxAmount || string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length != 3 || string.IsNullOrWhiteSpace(request.TermsVersion) || request.TermsVersion.Length > 40)
        {
            return ApiResponse<RenewalAuthorizationDetail>.Invalid("terms", AppResponseMessages.BusinessErrors.Validation118, AppResponseCodes.Messages.BusinessErrors.Validation118);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<RenewalAuthorizationDetail>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        if (!options.PublishedRenewal() || !string.Equals(options.RenewalTermsVersion, request.TermsVersion.Trim(), StringComparison.Ordinal) || !string.Equals(options.RenewalConditionFingerprint(), request.ConditionFingerprint, StringComparison.Ordinal))
        {
            return ApiResponse<RenewalAuthorizationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict144, AppResponseCodes.Messages.BusinessErrors.Conflict144);
        }

        var result = await renewalAuthorizationRepository.RegisterAsync(account.Value, request.CardId, userId, request.PlanCode.Trim(), request.Cycle.ToString(), request.MaxAmount, request.Currency.Trim(), request.TermsVersion.Trim(), clock.GetUtcNow().UtcDateTime, Encoding.UTF8.GetBytes(options.RenewalTermsText), options.RenewalConditionFingerprint(), options.RenewalTermsUrl, cancellationToken);
        return result is null ? ApiResponse<RenewalAuthorizationDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict145, AppResponseCodes.Messages.BusinessErrors.Conflict145) : ApiResponse<RenewalAuthorizationDetail>.Ok(Detail(result), AppResponseMessages.EndpointOperations.RenewalAuthorizationAuthorize, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationAuthorize);
    }

    /// <summary>Revoca las condiciones para nuevos cobros y conserva el historial.</summary>
    public async Task<ApiResponse<RenewalRevocationResult>> RevokeAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<RenewalRevocationResult>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        var revoked = await renewalAuthorizationRepository.RevokeAsync(account.Value, userId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return revoked.Revoked ? ApiResponse<RenewalRevocationResult>.Ok(revoked, AppResponseMessages.EndpointOperations.RenewalAuthorizationRevoke, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationRevoke) : ApiResponse<RenewalRevocationResult>.Conflict(AppResponseMessages.BusinessErrors.Conflict146, AppResponseCodes.Messages.BusinessErrors.Conflict146);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    private static bool EvidenceIntegrates(RenewalAuthorization authorization)
    {
        return authorization.TermsTextUtf8 is { Length: > 0 } && !string.IsNullOrEmpty(authorization.TermsUrl)
            && string.Equals(Convert.ToHexString(SHA256.HashData(authorization.TermsTextUtf8)), authorization.ConditionFingerprint, StringComparison.Ordinal);
    }

    private static RenewalAuthorizationDetail Detail(RenewalAuthorization authorization)
    {
        return new RenewalAuthorizationDetail(authorization.PublicId, authorization.PaymentCard.PublicId, authorization.PlanCode, authorization.Cycle, authorization.MaxAmount, authorization.Currency, authorization.TermsVersion, authorization.AcceptedAt, false, Encoding.UTF8.GetString(authorization.TermsTextUtf8), authorization.ConditionFingerprint, authorization.TermsUrl);
    }
}