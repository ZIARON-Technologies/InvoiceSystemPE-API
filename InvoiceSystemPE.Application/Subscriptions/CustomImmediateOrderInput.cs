namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Desglose confirmado para crear una orden de mejora inmediata.</summary>
public sealed record CustomImmediateOrderInput(Guid IdempotencyKey, bool Accepts, ImmediateProposalQuote Quote);