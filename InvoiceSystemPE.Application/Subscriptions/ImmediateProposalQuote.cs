namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Cálculo informativo de una mejora inmediata, sin reservar, contratar ni cobrar.</summary>
public sealed record ImmediateProposalQuote(Guid ProposalId, DateTime QueriedAt, DateTime PeriodEnd, decimal CyclePrice, decimal ConsumedNotCredit, decimal ProportionalCost, decimal ReferentialAmount);