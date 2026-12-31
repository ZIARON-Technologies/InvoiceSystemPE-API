namespace InvoiceSystemPE.Domain.Models;

/// <summary>Información mínima de una incidencia de pago pendiente de revisión.</summary>
public sealed record PaymentIncidentDetail(Guid PaymentId, Guid AccountId, string Account, decimal Amount, string Currency, long ReturnedCents, bool Dispute, bool Reversion, DateTime VerifiedAt);