namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos administrativos de un cupón; todavía no acredita una redención.</summary>
public sealed record PromoCouponDetail(Guid PublicId, string Code, decimal Percentage, DateTime ValidFrom, DateTime? ValidUntil, int? DurationDays, int? DurationMonths, int? MaxUses, string PlanCode, Guid? PublicIdAccount, bool Active, DateTime CreatedAt);