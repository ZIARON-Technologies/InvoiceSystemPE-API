namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Desglose promocional que el propietario confirma antes del pago.</summary>
public sealed record CouponTerms(string Code, decimal Percentage, decimal BasePrice, decimal Discount, int? DurationDays, int? DurationMonths, DateTime? ReservationExpiresAt);