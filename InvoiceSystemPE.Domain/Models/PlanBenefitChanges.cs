namespace InvoiceSystemPE.Domain.Models;

/// <summary>Lista ordenada de beneficios y versión del plan consultada.</summary>
public sealed record PlanBenefitChanges(DateTime? ExpectedVersion, IReadOnlyList<string> Benefits);