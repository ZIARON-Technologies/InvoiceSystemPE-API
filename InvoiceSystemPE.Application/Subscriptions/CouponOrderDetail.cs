namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Orden comercial y reserva promocional aún no pagada.</summary>
public sealed record CouponOrderDetail(SubscriptionOrderDetail Order, string CouponCode, decimal BasePrice, decimal Discount, DateTime? ReservationExpiresAt, decimal Percentage, int? DurationDays, int? DurationMonths);