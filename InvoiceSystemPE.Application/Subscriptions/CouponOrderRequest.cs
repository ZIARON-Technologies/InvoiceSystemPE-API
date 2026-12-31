using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Plan y desglose mostrado que se desea reservar con un cupón.</summary>
public sealed record CouponOrderRequest(string PlanCode, BillingCycle Cycle, string CouponCode, decimal ExpectedPrice, decimal ExpectedDiscount, Guid IdempotencyKey);