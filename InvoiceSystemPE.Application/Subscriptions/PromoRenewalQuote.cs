using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Cálculo informativo de una renovación con promoción aún vigente.</summary>
public sealed record PromoRenewalQuote(string PlanCode, BillingCycle Cycle, DateTime Start, DateTime End, string CouponCode, decimal Percentage, decimal Price, decimal Discount, decimal Total, DateTime CoverageEnd);