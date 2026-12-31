namespace InvoiceSystemPE.Domain.Models;

/// <summary>Ítem que la empresa vende con frecuencia, con el precio de su última venta.</summary>
/// <param name="Description">Descripción emitida.</param>
/// <param name="UnitPrice">Precio unitario con impuestos de la última venta.</param>
/// <param name="IgvAffectationType">Afectación del IGV de la última venta (catálogo 07).</param>
/// <param name="Times">Cuántas veces se vendió en el período consultado.</param>
public sealed record FrequentItem(string Description, decimal UnitPrice, string IgvAffectationType, int Times);