using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Plan y cupón que se desean simular, sin reservar su uso.</summary>
public sealed record CouponQuoteRequest(string PlanCode, BillingCycle Cycle, string CouponCode);