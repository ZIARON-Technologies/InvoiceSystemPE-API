using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones de renovación aceptadas por el titular.</summary>
public sealed record RenewalAuthorizationRequest(Guid CardId, string PlanCode, BillingCycle Cycle, decimal MaxAmount, string Currency, string TermsVersion, bool AcceptsTerms, string ConditionFingerprint = null);