using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones aceptadas; la ejecución automática todavía no está disponible.</summary>
public sealed record RenewalAuthorizationDetail(Guid Id, Guid CardId, string PlanCode, BillingCycle Cycle, decimal MaxAmount, string Currency, string TermsVersion, DateTime AcceptedAt, bool AvailableAutomaticCharge, string TermsText, string ConditionFingerprint, string TermsUrl);