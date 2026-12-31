using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Propuesta comercial y aceptación; no representa una contratación ni un pago.</summary>
public sealed record CustomProposalDetail(Guid Id, int Version, string BasePlanCode, string BasePlanName, decimal Price, string Currency, BillingCycle Cycle, int? MaxCompanies, int? MaxUsers, int? MaxDocuments, bool AllowsApi, string Terms, DateTime ExpiresAt, DateTime CreatedAt, DateTime? AcceptedAt, DateTime? ReplacedAt, decimal? RenewalPrice);