using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simula cambios sin crear órdenes, pagos ni suscripciones.</summary>
public sealed class ChangeQuoteService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, TimeProvider clock, ICouponRepository couponRepository) : IChangeQuoteService
{
    /// <summary>Calcula el precio referencial de un primer período con cupón elegible.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<ChangeQuote>> QueryAsync(int companyId, Guid userPublicId, ChangeQuoteRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (request is null || string.IsNullOrWhiteSpace(request.PlanCode) || !Enum.IsDefined(request.Cycle))
        {
            return ApiResponse<ChangeQuote>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation083, AppResponseCodes.Messages.BusinessErrors.Validation083);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<ChangeQuote>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden022, AppResponseCodes.Messages.BusinessErrors.Forbidden022);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var current = accountId is null ? null : await subscriptionRepository.CurrentAsync(accountId.Value, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var period = current?.SubscriptionPeriod;
        if (current is null || current.Status != SubscriptionStatus.Active || period is null || period.BlockedByPayment || current.StartDate != period.Start || current.EndDate != period.End || period.Start > now || period.End <= now || period.End <= period.Start || (period.ValueForCredit ?? period.Amount) < 0 || (period.CycleReferencePrice ?? period.Amount) < 0 || period.Currency != "PEN")
        {
            return ApiResponse<ChangeQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict088, AppResponseCodes.Messages.BusinessErrors.Conflict088);
        }

        var plans = await subscriptionRepository.ListPlansAsync(cancellationToken);
        var plan = plans.FirstOrDefault(x => string.Equals(x.Code, request.PlanCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (plan is null)
        {
            return ApiResponse<ChangeQuote>.NotFound(AppResponseMessages.BusinessErrors.NotFound027, AppResponseCodes.Messages.BusinessErrors.NotFound027);
        }

        var price = request.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice;
        if (price <= 0)
        {
            return ApiResponse<ChangeQuote>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation084, AppResponseCodes.Messages.BusinessErrors.Validation084);
        }

        if (request.OnFinish)
        {
            var end = request.Cycle == BillingCycle.Monthly ? period.End.AddMonths(1) : period.End.AddYears(1);
            decimal discount = 0;
            if (period.PlanCode == plan.Code && period.Cycle == request.Cycle)
            {
                var promotion = await couponRepository.GetPeriodPromotionAsync(accountId.Value, period.Id, cancellationToken);
                if (promotion is not null)
                {
                    (discount, _) = InvoiceSystemPE.Domain.Entities.CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, period.End, end);
                }
            }

            return ApiResponse<ChangeQuote>.Ok(new ChangeQuote(plan.Code, plan.Name, request.Cycle, true, now, period.End, end, price, 0, price, price - discount, discount), AppResponseMessages.EndpointOperations.SubscriptionQuoteChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionQuoteChange);
        }

        if (await subscriptionRepository.ObservedCreditAsync(accountId.Value, period.Id, cancellationToken))
        {
            return ApiResponse<ChangeQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
        }

        if (request.Cycle != period.Cycle || price <= (period.CycleReferencePrice ?? period.Amount) || string.Equals(plan.Code, period.PlanCode, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<ChangeQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict090, AppResponseCodes.Messages.BusinessErrors.Conflict090);
        }

        if (!KeepsLimit(period.MaxCompanies, plan.MaxCompanies) || !KeepsLimit(period.MaxUsers, plan.MaxUsers)
            || !KeepsLimit(period.MaxMonthlyDocuments, plan.MaxMonthlyDocuments) || period.AllowsApi && !plan.AllowsApi)
        {
            return ApiResponse<ChangeQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict091, AppResponseCodes.Messages.BusinessErrors.Conflict091);
        }

        // Se usa el tiempo real restante y se redondea cada componente a céntimos antes de calcular el saldo.
        var proportion = (decimal)(period.End - now).Ticks / (period.End - period.Start).Ticks;
        var credit = decimal.Round((period.ValueForCredit ?? period.Amount) * proportion, 2, MidpointRounding.AwayFromZero);
        var cost = decimal.Round(price * proportion, 2, MidpointRounding.AwayFromZero);
        if (credit > cost)
        {
            return ApiResponse<ChangeQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict092, AppResponseCodes.Messages.BusinessErrors.Conflict092);
        }

        var amount = cost - credit;

        return ApiResponse<ChangeQuote>.Ok(new ChangeQuote(plan.Code, plan.Name, request.Cycle, false, now, now, period.End, price, credit, cost, amount), AppResponseMessages.EndpointOperations.SubscriptionQuoteChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionQuoteChange);
    }

    /// <summary>El destino conserva un límite si es ilimitado o iguala o supera al anterior.</summary>
    private static bool KeepsLimit(int? previous, int? destination)
    {
        return destination is null || previous is not null && destination >= previous;
    }
}