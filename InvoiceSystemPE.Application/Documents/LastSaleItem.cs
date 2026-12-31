namespace InvoiceSystemPE.Application.Documents;

/// <summary>Ítem de la última venta.</summary>
/// <param name="Description">Descripción emitida.</param>
/// <param name="Quantity">Cantidad.</param>
/// <param name="UnitPrice">Precio unitario con impuestos, antes del descuento que haya tenido esa venta.</param>
/// <param name="IgvAffectationType">Afectación del IGV (catálogo 07).</param>
public sealed record LastSaleItem(string Description, decimal Quantity, decimal UnitPrice, string IgvAffectationType);