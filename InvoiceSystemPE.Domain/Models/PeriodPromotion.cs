namespace InvoiceSystemPE.Domain.Models;

/// <summary>Condiciones de una promoción aplicada y fecha original de su cobertura.</summary>
public sealed record PeriodPromotion(string Code, decimal Percentage, int? DurationDays, int? DurationMonths, DateTime StartUtc);