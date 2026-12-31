namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Clave para registrar una orden sin duplicar reintentos.</summary>
public sealed record CustomProposalOrderInput(Guid IdempotencyKey);