namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Un ítem de la venta tal como lo ingresa el usuario.
/// </summary>
/// <param name="Quantity">Cantidad vendida (hasta 10 decimales).</param>
/// <param name="UnitPrice">
/// Precio unitario <b>con IGV</b>. En operaciones gratuitas es el valor referencial unitario
/// (lo que costaría el bien o servicio), porque no se cobra.
/// </param>
/// <param name="IgvAffectationType">Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto, 11–16/21/31–37 gratuitas…</param>
/// <param name="PercentageDiscount">Descuento del ítem que afecta la base imponible, de 0 a 100.</param>
/// <param name="IcbperTaxable">Si es una bolsa de plástico afecta al ICBPER (la cantidad es el número de bolsas).</param>
/// <param name="AmountDiscount">
/// Descuento del ítem como importe <b>con IGV</b> (lo que el cliente deja de pagar por la línea), en lugar del porcentaje.
/// </param>
public sealed record SaleItem(
    decimal Quantity,
    decimal UnitPrice,
    string IgvAffectationType,
    decimal PercentageDiscount = 0m,
    bool IcbperTaxable = false,
    decimal AmountDiscount = 0m);