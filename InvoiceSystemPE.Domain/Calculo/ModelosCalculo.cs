namespace InvoiceSystemPE.Domain.Calculo;

/// <summary>
/// Un ítem de la venta tal como lo ingresa el usuario.
/// </summary>
/// <param name="Cantidad">Cantidad vendida (hasta 10 decimales).</param>
/// <param name="PrecioUnitario">
/// Precio unitario <b>con IGV</b>. En operaciones gratuitas es el valor referencial unitario
/// (lo que costaría el bien o servicio), porque no se cobra.
/// </param>
/// <param name="TipoAfectacionIgv">Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto, 11–16/21/31–37 gratuitas…</param>
/// <param name="DescuentoPorcentaje">Descuento del ítem que afecta la base imponible, de 0 a 100.</param>
/// <param name="AfectoIcbper">Si es una bolsa de plástico afecta al ICBPER (la cantidad es el número de bolsas).</param>
/// <param name="DescuentoMonto">
/// Descuento del ítem como importe <b>con IGV</b> (lo que el cliente deja de pagar por la línea), en lugar del porcentaje.
/// </param>
public sealed record ItemVenta(
    decimal Cantidad,
    decimal PrecioUnitario,
    string TipoAfectacionIgv,
    decimal DescuentoPorcentaje = 0m,
    bool AfectoIcbper = false,
    decimal DescuentoMonto = 0m);

/// <summary>
/// Parámetros que dependen de la empresa y de la fecha de emisión; no van fijos en el código.
/// </summary>
/// <param name="PorcentajeIgv">Tasa del IGV en porcentaje: 18 o 10.5.</param>
/// <param name="IcbperPorBolsa">Monto del ICBPER por bolsa vigente en la fecha de emisión.</param>
/// <param name="DescuentoGlobalPorcentaje">Descuento global que afecta la base imponible, de 0 a 100.</param>
public sealed record ParametrosCalculo(
    decimal PorcentajeIgv,
    decimal IcbperPorBolsa = 0m,
    decimal DescuentoGlobalPorcentaje = 0m);

/// <summary>
/// Importes de un ítem ya calculados, como van en el XML.
/// </summary>
/// <param name="ValorUnitario">Valor unitario sin IGV (0 en operaciones gratuitas).</param>
/// <param name="PrecioUnitario">Precio unitario con IGV que paga el cliente (0 en operaciones gratuitas).</param>
/// <param name="ValorReferencialUnitario">Solo en operaciones gratuitas: valor referencial unitario.</param>
/// <param name="BaseDescuento">Monto sobre el que se aplica el descuento del ítem (valor unitario × cantidad).</param>
/// <param name="Descuento">Descuento del ítem, sin IGV.</param>
/// <param name="ValorVenta">Valor de venta del ítem (base imponible).</param>
/// <param name="Igv">IGV del ítem. En gratuitas gravadas se informa, pero no se cobra.</param>
/// <param name="Icbper">Impuesto a las bolsas plásticas del ítem.</param>
/// <param name="Total">Lo que se cobra por el ítem (0 en operaciones gratuitas).</param>
public sealed record ItemCalculado(
    decimal ValorUnitario,
    decimal PrecioUnitario,
    decimal ValorReferencialUnitario,
    decimal BaseDescuento,
    decimal Descuento,
    decimal ValorVenta,
    decimal Igv,
    decimal Icbper,
    decimal Total);

/// <summary>
/// Totales del comprobante, como los valida SUNAT.
/// </summary>
/// <param name="TotalGratuito">Suma del valor de venta de las operaciones gratuitas.</param>
/// <param name="IgvGratuito">IGV de las operaciones gratuitas gravadas (se informa, no se cobra).</param>
/// <param name="BaseDescuentoGlobal">Monto sobre el que se aplica el descuento global.</param>
/// <param name="DescuentoGlobal">Descuento global, sin IGV.</param>
/// <param name="TotalDescuentos">Descuentos de ítem más descuento global (informativo).</param>
/// <param name="TotalImpuestos">IGV + ICBPER (no incluye el IGV de las gratuitas).</param>
/// <param name="TotalValorVenta">Gravado + exonerado + inafecto + exportación, ya con el descuento global.</param>
/// <param name="TotalPrecioVenta">Total valor de venta + impuestos.</param>
/// <param name="Total">Importe total a pagar.</param>
public sealed record TotalesCalculados(
    decimal TotalGravado,
    decimal TotalExonerado,
    decimal TotalInafecto,
    decimal TotalExportacion,
    decimal TotalGratuito,
    decimal IgvGratuito,
    decimal BaseDescuentoGlobal,
    decimal DescuentoGlobal,
    decimal TotalDescuentos,
    decimal TotalIgv,
    decimal TotalIcbper,
    decimal TotalImpuestos,
    decimal TotalValorVenta,
    decimal TotalPrecioVenta,
    decimal Total);

public sealed record ResultadoCalculo(IReadOnlyList<ItemCalculado> Items, TotalesCalculados Totales);