using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simulación del primer período; no reserva el cupón ni garantiza el precio.</summary>
public sealed record CouponQuote(string PlanCode, string PlanName, BillingCycle Cycle, string CouponCode, decimal Percentage, decimal PeriodPrice, decimal Discount, decimal Total, DateTime ReferentialStart, DateTime ReferentialEnd, DateTime ReferentialCoverageEnd, bool IsReferential);