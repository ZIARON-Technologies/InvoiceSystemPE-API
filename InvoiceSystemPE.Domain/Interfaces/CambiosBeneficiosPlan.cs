namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Lista ordenada de beneficios y versión del plan consultada.</summary>
public sealed record CambiosBeneficiosPlan(DateTime? VersionEsperada, IReadOnlyList<string> Beneficios);