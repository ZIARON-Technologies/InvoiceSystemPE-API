namespace InvoiceSystemPE.Domain.Models;

/// <summary>Desglose confirmado por el titular al solicitar una orden inmediata.</summary>
public sealed record ImmediateCustomOrderRequest(int AccountId, Guid ProposalId, Guid UserId, Guid IdempotencyKey, DateTime QueriedAt, DateTime PeriodEnd, decimal CyclePrice, decimal Credit, decimal Cost, decimal Amount, DateTime ExpiresAt);