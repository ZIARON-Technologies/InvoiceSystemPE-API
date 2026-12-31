namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Condiciones iniciales de un cupón; las fechas deben expresarse en UTC.</summary>
public sealed record PromoCouponRequest(string Code, decimal Percentage, DateTime ValidFrom, DateTime? ValidUntil, int? DurationDays, int? DurationMonths, int? MaxUses, string PlanCode, Guid? PublicIdAccount);