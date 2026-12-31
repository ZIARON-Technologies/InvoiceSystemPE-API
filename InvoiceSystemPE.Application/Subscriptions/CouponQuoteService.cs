using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula un descuento proporcional referencial para el primer período de contratación.</summary>
public sealed class CouponQuoteService(IPlanQuoteService quotes, ISecurityRepository securityRepository, ICouponRepository couponRepository, TimeProvider clock) : ICouponQuoteService
{
    /// <summary>Calcula el precio referencial de un primer período con cupón elegible.</summary>
    public async Task<ApiResponse<CouponQuote>> QueryAsync(int companyId, Guid userPublicId, CouponQuoteRequest request, CancellationToken cancellationToken = default)
    {
        var code = request?.CouponCode?.Trim().ToUpperInvariant();
        if (request is null || string.IsNullOrWhiteSpace(code) || code.Length > 40 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            return ApiResponse<CouponQuote>.Invalid("coupon", AppResponseMessages.BusinessErrors.Validation085, AppResponseCodes.Messages.BusinessErrors.Validation085);
        }

        var basePlan = await quotes.QueryAsync(companyId, userPublicId, new PlanQuoteRequest(request.PlanCode, request.Cycle), cancellationToken);
        if (!basePlan.Status)
        {
            return basePlan.FailureType switch
            {
                ErrorType.Forbidden => ApiResponse<CouponQuote>.Forbidden(basePlan.Message, basePlan.MessageCode),
                ErrorType.NotFound => ApiResponse<CouponQuote>.NotFound(basePlan.Message, basePlan.MessageCode),
                ErrorType.Invalid => ApiResponse<CouponQuote>.Invalid(basePlan.FieldErrors, basePlan.MessageCode, basePlan.MessageCodes),
                _ => ApiResponse<CouponQuote>.Conflict(basePlan.Message ?? AppResponseMessages.Availability.PlanConsultationFailed, basePlan.MessageCode ?? (basePlan.Message is null ? AppResponseCodes.Messages.Availability.PlanConsultationFailed : null))
            };
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var coupon = accountId is null ? null : await couponRepository.GetAvailableAsync(code, accountId.Value, basePlan.Value.PlanCode, now, cancellationToken);
        if (coupon is null)
        {
            return ApiResponse<CouponQuote>.NotFound(AppResponseMessages.BusinessErrors.NotFound028, AppResponseCodes.Messages.BusinessErrors.NotFound028);
        }

        var (discount, end, coverageEnd) = CouponDiscountCalculation.Calculate(coupon, request.Cycle, basePlan.Value.ReferentialAmount, now);

        return ApiResponse<CouponQuote>.Ok(new CouponQuote(basePlan.Value.PlanCode, basePlan.Value.PlanName, request.Cycle, coupon.Code, coupon.Percentage, basePlan.Value.ReferentialAmount, discount, basePlan.Value.ReferentialAmount - discount, now, end, coverageEnd, true), AppResponseMessages.EndpointOperations.SubscriptionQuoteCoupon, AppResponseCodes.Messages.EndpointOperations.SubscriptionQuoteCoupon);
    }
}