using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Obtiene una vista preliminar del precio sin comprometer una transacción comercial.</summary>
public sealed class PlanQuoteService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, TimeProvider clock) : IPlanQuoteService
{
    /// <summary>Calcula el precio referencial de un primer período con cupón elegible.</summary>
    public async Task<ApiResponse<PlanQuote>> QueryAsync(int companyId, Guid userPublicId, PlanQuoteRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.PlanCode))
        {
            return ApiResponse<PlanQuote>.Invalid("planCode", AppResponseMessages.BusinessErrors.Validation086, AppResponseCodes.Messages.BusinessErrors.Validation086);
        }

        if (!Enum.IsDefined(request.Cycle))
        {
            return ApiResponse<PlanQuote>.Invalid("cycle", AppResponseMessages.BusinessErrors.Validation087, AppResponseCodes.Messages.BusinessErrors.Validation087);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<PlanQuote>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden023, AppResponseCodes.Messages.BusinessErrors.Forbidden023);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<PlanQuote>.NotFound(AppResponseMessages.BusinessErrors.NotFound029, AppResponseCodes.Messages.BusinessErrors.NotFound029);
        }

        var current = await subscriptionRepository.CurrentAsync(accountId.Value, cancellationToken);
        if (current is null || current.Status != SubscriptionStatus.Test)
        {
            return ApiResponse<PlanQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict093, AppResponseCodes.Messages.BusinessErrors.Conflict093);
        }

        var code = request.PlanCode.Trim();
        var plans = await subscriptionRepository.ListPlansAsync(cancellationToken);
        var plan = plans.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase));
        if (plan is null)
        {
            return ApiResponse<PlanQuote>.NotFound(AppResponseMessages.BusinessErrors.NotFound027, AppResponseCodes.Messages.BusinessErrors.NotFound027);
        }

        var amount = request.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice;
        if (amount <= 0)
        {
            return ApiResponse<PlanQuote>.Invalid("planCode", AppResponseMessages.BusinessErrors.Validation084, AppResponseCodes.Messages.BusinessErrors.Validation084);
        }

        return ApiResponse<PlanQuote>.Ok(new PlanQuote(plan.Code, plan.Name, request.Cycle, amount, clock.GetUtcNow().UtcDateTime, true), AppResponseMessages.EndpointOperations.SubscriptionQuote, AppResponseCodes.Messages.EndpointOperations.SubscriptionQuote);
    }
}