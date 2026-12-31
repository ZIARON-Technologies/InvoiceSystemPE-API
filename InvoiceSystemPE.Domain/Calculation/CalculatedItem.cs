namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Importes de un ítem ya calculados, como van en el XML.
/// </summary>
/// <param name="UnitValue">Valor unitario sin IGV (0 en operaciones gratuitas).</param>
/// <param name="UnitPrice">Precio unitario con IGV que paga el cliente (0 en operaciones gratuitas).</param>
/// <param name="UnitReferentialValue">Solo en operaciones gratuitas: valor referencial unitario.</param>
/// <param name="DiscountBase">Monto sobre el que se aplica el descuento del ítem (valor unitario × cantidad).</param>
/// <param name="Discount">Descuento del ítem, sin IGV.</param>
/// <param name="SaleValue">Valor de venta del ítem (base imponible).</param>
/// <param name="Igv">IGV del ítem. En gratuitas gravadas se informa, pero no se cobra.</param>
/// <param name="Icbper">Impuesto a las bolsas plásticas del ítem.</param>
/// <param name="Total">Lo que se cobra por el ítem (0 en operaciones gratuitas).</param>
public sealed record CalculatedItem(
    decimal UnitValue,
    decimal UnitPrice,
    decimal UnitReferentialValue,
    decimal DiscountBase,
    decimal Discount,
    decimal SaleValue,
    decimal Igv,
    decimal Icbper,
    decimal Total);