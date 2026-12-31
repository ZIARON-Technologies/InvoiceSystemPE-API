namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Totales del comprobante, como los valida SUNAT.
/// </summary>
/// <param name="TaxableTotal">Total de operaciones gravadas.</param>
/// <param name="ExemptTotal">Total de operaciones exoneradas.</param>
/// <param name="NontaxableTotal">Total de operaciones inafectas.</param>
/// <param name="ExportTotal">Total de exportaciones.</param>
/// <param name="FreeTotal">Suma del valor de venta de las operaciones gratuitas.</param>
/// <param name="FreeIgv">IGV de las operaciones gratuitas gravadas (se informa, no se cobra).</param>
/// <param name="GlobalDiscountBase">Monto sobre el que se aplica el descuento global.</param>
/// <param name="GlobalDiscount">Descuento global, sin IGV.</param>
/// <param name="DiscountsTotal">Descuentos de ítem más descuento global (informativo).</param>
/// <param name="TotalIgv">IGV total.</param>
/// <param name="TotalIcbper">ICBPER total (impuesto a las bolsas plásticas).</param>
/// <param name="TaxesTotal">IGV + ICBPER (no incluye el IGV de las gratuitas).</param>
/// <param name="SaleValueTotal">Gravado + exonerado + inafecto + exportación, ya con el descuento global.</param>
/// <param name="SalePriceTotal">Total valor de venta + impuestos.</param>
/// <param name="Total">Importe total a pagar.</param>
public sealed record CalculatedTotals(
    decimal TaxableTotal,
    decimal ExemptTotal,
    decimal NontaxableTotal,
    decimal ExportTotal,
    decimal FreeTotal,
    decimal FreeIgv,
    decimal GlobalDiscountBase,
    decimal GlobalDiscount,
    decimal DiscountsTotal,
    decimal TotalIgv,
    decimal TotalIcbper,
    decimal TaxesTotal,
    decimal SaleValueTotal,
    decimal SalePriceTotal,
    decimal Total);