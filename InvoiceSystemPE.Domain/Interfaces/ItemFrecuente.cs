namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Ítem que la empresa vende con frecuencia, con el precio de su última venta.</summary>
/// <param name="Descripcion">Descripción emitida.</param>
/// <param name="PrecioUnitario">Precio unitario con impuestos de la última venta.</param>
/// <param name="TipoAfectacionIgv">Afectación del IGV de la última venta (catálogo 07).</param>
/// <param name="Veces">Cuántas veces se vendió en el período consultado.</param>
public sealed record ItemFrecuente(string Descripcion, decimal PrecioUnitario, string TipoAfectacionIgv, int Veces);