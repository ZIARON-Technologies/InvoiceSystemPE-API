namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Un ítem del comprobante emitido.
/// </summary>
public sealed record ItemDetail(
    int Order,
    string Code,
    string Description,
    string UnitOfMeasure,
    decimal Quantity,
    decimal UnitValue,
    decimal UnitPrice,
    string IgvAffectationType,
    decimal Discount,
    decimal SaleValue,
    decimal Igv,
    decimal Icbper,
    decimal Total,
    string SunatProductCode)
{
    /// <summary>Precio unitario con IGV antes del descuento (igual a <c>UnitPrice</c> si no tiene).</summary>
    public decimal ListPrice { get; init; }

    /// <summary>Descuento del ítem con IGV: lo que el cliente dejó de pagar por la línea.</summary>
    public decimal DiscountWithIgv { get; init; }
}