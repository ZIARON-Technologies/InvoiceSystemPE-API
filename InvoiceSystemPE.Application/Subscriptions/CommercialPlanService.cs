using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Application.Localization;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Valida cambios del catálogo comercial y conserva condiciones anteriores en órdenes y períodos.</summary>
public sealed class CommercialPlanService(ICommercialPlanRepository commercialPlanRepository, IUserRepository userRepository, ITextService textService, TimeProvider clock) : ICommercialPlanService
{
    /// <summary>Actualiza la lista ordenada de beneficios con control de versión.</summary>
    public async Task<ApiResponse<bool>> UpdateBenefitsAsync(Guid operatorId, string code, PlanBenefitChanges changes, CancellationToken cancellationToken = default)
    {
        var planCode = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(planCode) || planCode.Length > 20 || planCode.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || changes?.Benefits is null || changes.Benefits.Count > 20
            || changes.Benefits.Any(x => string.IsNullOrWhiteSpace(x) || x.Trim().Length > 160 || x.Any(char.IsControl)))
        {
            return ApiResponse<bool>.Invalid("benefits", AppResponseMessages.BusinessErrors.Validation106, AppResponseCodes.Messages.BusinessErrors.Validation106);
        }

        var texts = changes.Benefits.Select(x => x.Trim()).ToArray();
        if (texts.Distinct(StringComparer.OrdinalIgnoreCase).Count() != texts.Length)
        {
            return ApiResponse<bool>.Invalid("benefits", AppResponseMessages.BusinessErrors.Validation107, AppResponseCodes.Messages.BusinessErrors.Validation107);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.plans.benefits", Entity = nameof(SubscriptionPlan), EntityId = planCode, Date = clock.GetUtcNow().UtcDateTime };
        var updated = await commercialPlanRepository.UpdateBenefitsAsync(planCode, new PlanBenefitChanges(changes.ExpectedVersion, texts), audit, cancellationToken);
        return updated ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPlansUpdateBenefits, AppResponseCodes.Messages.EndpointOperations.PlatformPlansUpdateBenefits) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict126, AppResponseCodes.Messages.BusinessErrors.Conflict126);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<CommercialPlanDetail>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var list = await commercialPlanRepository.ListAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<CommercialPlanDetail>>.Ok([.. list.Select(x => new CommercialPlanDetail(x.Code, x.Name, x.Description, x.MonthlyPrice, x.AnnualPrice, x.MaxCompanies, x.MaxUsers, x.MaxMonthlyDocuments, x.AllowsApi, x.Active, x.ModifiedAt, [.. x.Benefits.OrderBy(b => b.Order).Select(b => b.Text)], PlanTexts.Translations(x)))], AppResponseMessages.EndpointOperations.PlatformPlansList, AppResponseCodes.Messages.EndpointOperations.PlatformPlansList);
    }

    /// <summary>Actualiza una versión observada y registra la acción del operador.</summary>
    public async Task<ApiResponse<bool>> UpdateAsync(Guid operatorId, string code, CommercialPlanChanges changes, CancellationToken cancellationToken = default)
    {
        var planCode = code?.Trim().ToUpperInvariant();
        var name = changes?.Name?.Trim();
        var description = changes?.Description?.Trim();
        if (string.IsNullOrEmpty(planCode) || planCode.Length > 20 || planCode.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrWhiteSpace(name) || name.Length > 60 || name.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(description) || description.Length > 180 || description.Any(char.IsControl)
            || changes.MonthlyPrice < 0 || changes.AnnualPrice < 0 || changes.MonthlyPrice > 99999999 || changes.AnnualPrice > 99999999
            || decimal.Round(changes.MonthlyPrice, 2) != changes.MonthlyPrice || decimal.Round(changes.AnnualPrice, 2) != changes.AnnualPrice
            || changes.MaxCompanies is <= 0 || changes.MaxUsers is <= 0 || changes.MaxMonthlyDocuments is <= 0
            || (changes.MonthlyPrice == 0 || changes.AnnualPrice == 0) && (changes.MonthlyPrice != changes.AnnualPrice || changes.AllowsApi))
        {
            return ApiResponse<bool>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation108, AppResponseCodes.Messages.BusinessErrors.Validation108);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var updatedChanges = changes with { Name = name, Description = description };
        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.plans.update", Entity = nameof(SubscriptionPlan), EntityId = planCode, Date = clock.GetUtcNow().UtcDateTime };
        var updated = await commercialPlanRepository.UpdateAsync(planCode, updatedChanges, audit, cancellationToken);
        return updated ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPlansUpdate, AppResponseCodes.Messages.EndpointOperations.PlatformPlansUpdate) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict126, AppResponseCodes.Messages.BusinessErrors.Conflict126);
    }

    /// <summary>
    /// Crea o reemplaza la traducción de un plan a otro idioma (nombre, descripción y beneficios) con control de versión
    /// y registra la acción del operador.
    /// </summary>
    /// <param name="operatorId">Identificador público del operador de la plataforma.</param>
    /// <param name="code">Código del plan.</param>
    /// <param name="language">Código BCP 47 del idioma de la traducción.</param>
    /// <param name="changes">Textos traducidos y versión observada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se guardó.</returns>
    public async Task<ApiResponse<bool>> UpdateTranslationAsync(Guid operatorId, string code, string language, PlanTranslationChanges changes, CancellationToken cancellationToken = default)
    {
        var planCode = code?.Trim().ToUpperInvariant();
        var name = changes?.Name?.Trim();
        var description = changes?.Description?.Trim();
        var benefits = changes?.Benefits?.Select(x => x?.Trim()).ToList();
        if (string.IsNullOrEmpty(planCode) || planCode.Length > 20 || planCode.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrWhiteSpace(name) || name.Length > 60 || name.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(description) || description.Length > 180 || description.Any(char.IsControl)
            || benefits is null || benefits.Count > 20 || benefits.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 160 || x.Any(char.IsControl)))
        {
            return ApiResponse<bool>.Invalid("translation", AppResponseMessages.BusinessErrors.Validation144, AppResponseCodes.Messages.BusinessErrors.Validation144);
        }

        var languageCode = await textService.MatchLanguageAsync(language, cancellationToken);
        if (languageCode is null || !string.Equals(languageCode, language?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<bool>.Invalid("language", AppResponseMessages.BusinessErrors.Validation143, AppResponseCodes.Messages.BusinessErrors.Validation143);
        }

        var operatorUser = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorUser is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var audit = new AuditLog { UserId = operatorUser.Id, Action = "platform.plans.translation", Entity = nameof(SubscriptionPlan), EntityId = planCode, Date = clock.GetUtcNow().UtcDateTime };
        var updated = await commercialPlanRepository.UpdateTranslationAsync(planCode, languageCode, new PlanTranslationChanges(name, description, benefits, changes.ExpectedVersion), audit, cancellationToken);

        return updated
            ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPlansUpdateTranslation, AppResponseCodes.Messages.EndpointOperations.PlatformPlansUpdateTranslation)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict126, AppResponseCodes.Messages.BusinessErrors.Conflict126);
    }
}