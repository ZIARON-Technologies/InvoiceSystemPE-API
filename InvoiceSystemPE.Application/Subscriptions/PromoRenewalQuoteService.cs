using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula de forma informativa la cobertura promocional de una renovación del mismo plan.</summary>
public sealed class PromoRenewalQuoteService(IChangeQuoteService changes, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, ICouponRepository couponRepository) : IPromoRenewalQuoteService
{
    /// <summary>Consulta una renovación sin reservar, cobrar ni modificar la suscripción.</summary>
    public async Task<ApiResponse<PromoRenewalQuote>> QueryAsync(int companyId, Guid userId, ChangeQuoteRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || !request.OnFinish)
        {
            return ApiResponse<PromoRenewalQuote>.Invalid("request", AppResponseMessages.BusinessErrors.Validation089, AppResponseCodes.Messages.BusinessErrors.Validation089);
        }

        var changeBase = await changes.QueryAsync(companyId, userId, request, cancellationToken);
        if (!changeBase.Status)
        {
            return ApiResponse<PromoRenewalQuote>.Conflict(changeBase.Message ?? AppResponseMessages.Availability.RenewalConsultationFailed, changeBase.MessageCode ?? (changeBase.Message is null ? AppResponseCodes.Messages.Availability.RenewalConsultationFailed : null));
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var current = accountId is null ? null : await subscriptionRepository.CurrentAsync(accountId.Value, cancellationToken);
        var period = current?.SubscriptionPeriod;
        if (period is null || !string.Equals(period.PlanCode, changeBase.Value.PlanCode, StringComparison.Ordinal) || period.Cycle != request.Cycle)
        {
            return ApiResponse<PromoRenewalQuote>.Conflict(AppResponseMessages.BusinessErrors.Conflict096, AppResponseCodes.Messages.BusinessErrors.Conflict096);
        }

        var promotion = await couponRepository.GetPeriodPromotionAsync(accountId.Value, period.Id, cancellationToken);
        if (promotion is null)
        {
            return ApiResponse<PromoRenewalQuote>.NotFound(AppResponseMessages.BusinessErrors.NotFound030, AppResponseCodes.Messages.BusinessErrors.NotFound030);
        }

        var quote = changeBase.Value;
        var (discount, coverageEnd) = CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, quote.PeriodPrice, promotion.StartUtc, quote.ProposedStart, quote.ProposedEnd);
        return ApiResponse<PromoRenewalQuote>.Ok(new PromoRenewalQuote(quote.PlanCode, request.Cycle, quote.ProposedStart, quote.ProposedEnd, promotion.Code, promotion.Percentage, quote.PeriodPrice, discount, quote.PeriodPrice - discount, coverageEnd));
    }
}