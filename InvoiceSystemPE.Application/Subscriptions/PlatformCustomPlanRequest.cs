namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Necesidades comerciales e identificador público de la cuenta solicitante.</summary>
public sealed record PlatformCustomPlanRequest(Guid AccountId, string Account, CustomPlanRequestDetail Request, CustomProposalDetail CurrentProposal, string Status);