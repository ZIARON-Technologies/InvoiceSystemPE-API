namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Retención del IGV informada en la factura (en la moneda del comprobante).
/// </summary>
/// <param name="Percentage">Tasa (3 %).</param>
/// <param name="Base">Importe de la operación.</param>
/// <param name="Amount">Monto retenido.</param>
public sealed record WithholdingDetail(decimal Percentage, decimal Base, decimal Amount);