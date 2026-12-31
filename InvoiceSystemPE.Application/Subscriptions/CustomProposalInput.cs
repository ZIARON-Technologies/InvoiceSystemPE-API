using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones comerciales propuestas para una solicitud.</summary>
public sealed record CustomProposalInput(decimal Price, string Currency, BillingCycle Cycle, int? MaxCompanies, int? MaxUsers, int? MaxDocuments, bool AllowsApi, string Terms, DateTime ExpiresAt, string BasePlanCode, decimal? RenewalPrice = null);