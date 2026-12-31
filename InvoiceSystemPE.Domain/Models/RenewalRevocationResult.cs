namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de revocar la renovación y estado de un intento ya iniciado.</summary>
public sealed record RenewalRevocationResult(bool Revoked, bool PendingCharge);