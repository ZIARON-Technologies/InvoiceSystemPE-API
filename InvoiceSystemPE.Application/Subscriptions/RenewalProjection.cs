namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Estimación informativa de la renovación autorizada; no reserva ni realiza un cobro.</summary>
public sealed record RenewalProjection(DateTime ProposedStart, DateTime ProposedEnd, decimal PeriodPrice, decimal PromoDiscount, decimal ReferentialAmount, decimal MaxAmount, string Currency, bool LimitInside, bool AvailableAutomaticCharge);