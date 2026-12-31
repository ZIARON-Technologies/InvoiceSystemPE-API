namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Resultado del cálculo de un comprobante: sus ítems calculados y los totales.
/// </summary>
public sealed record CalculationResult(IReadOnlyList<CalculatedItem> Items, CalculatedTotals Totals);