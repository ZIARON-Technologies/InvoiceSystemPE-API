using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Contrasta el desglose aceptado con la reserva conservada por el servidor.</summary>
internal static class CouponConditionValidator
{
    /// <summary>Compara las condiciones sin volver a calcular un precio ya reservado.</summary>
    public static bool Matches(SubscriptionOrder order, CouponRedemption reservation, CouponTerms terms)
    {
        if (reservation is null)
        {
            return terms is null;
        }

        if (reservation.Coupon is null || reservation.Status is not (CouponRedemptionStatus.Reserved or CouponRedemptionStatus.Applied))
        {
            return false;
        }

        var expected = Map(order, reservation);
        return expected == terms;
    }

    /// <summary>Proyecta el desglose reservado para mostrarlo al titular.</summary>
    public static CouponTerms Map(SubscriptionOrder order, CouponRedemption reservation)
    {
        return reservation is null || reservation.Coupon is null ? null : new CouponTerms(reservation.Coupon.Code, reservation.Percentage, order.Amount + reservation.Discount, reservation.Discount, reservation.Coupon.DurationDays, reservation.Coupon.DurationMonths, reservation.ReservationExpiresAt);
    }
}