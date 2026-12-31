using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cálculo proporcional de un cupón sobre los períodos cubiertos por la promoción.</summary>
public static class CouponDiscountCalculation
{
    /// <summary>Devuelve el descuento y los límites referenciales de cobertura.</summary>
    public static (decimal Discount, DateTime PeriodEnd, DateTime CoverageEnd) Calculate(PromoCoupon coupon, BillingCycle cycle, decimal price, DateTime startUtc)
    {
        var end = cycle == BillingCycle.Monthly ? startUtc.AddMonths(1) : startUtc.AddYears(1);
        var (discount, coverageEnd) = CalculatePeriod(coupon.Percentage, coupon.DurationDays, coupon.DurationMonths, price, startUtc, startUtc, end);

        return (discount, end, coverageEnd);
    }

    /// <summary>Calcula la parte del período cubierta desde el inicio original de la promoción.</summary>
    public static (decimal Discount, DateTime CoverageEnd) CalculatePeriod(decimal percentage, int? durationDays, int? durationMonths, decimal price, DateTime promotionStartUtc, DateTime periodStartUtc, DateTime periodEndUtc)
    {
        if (percentage is < 0 or > 100 || price < 0 || durationDays is <= 0 || durationMonths is <= 0 || durationDays is not null && durationMonths is not null || periodEndUtc <= periodStartUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(percentage), AppResponseMessages.DomainFailures.InvalidPromotion);
        }

        var promotionEnd = DateTime.MaxValue;
        if (durationDays is { } days)
        {
            promotionEnd = promotionStartUtc.AddDays(days);
        }
        else if (durationMonths is { } months)
        {
            promotionEnd = promotionStartUtc.AddMonths(months);
        }

        var coverageStart = periodStartUtc > promotionStartUtc ? periodStartUtc : promotionStartUtc;
        var coverageEnd = periodEndUtc < promotionEnd ? periodEndUtc : promotionEnd;
        if (coverageEnd <= coverageStart)
        {
            return (0, periodStartUtc);
        }

        var proportion = (decimal)(coverageEnd - coverageStart).Ticks / (periodEndUtc - periodStartUtc).Ticks;
        return (decimal.Round(price * percentage / 100m * proportion, 2, MidpointRounding.AwayFromZero), coverageEnd);
    }
}