namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Un ítem tal como lo ingresa el usuario.
/// </summary>
/// <param name="Code">Código interno del producto (opcional).</param>
/// <param name="Description">Descripción que aparece en el comprobante.</param>
/// <param name="UnitOfMeasure">Catálogo 03: NIU unidad, ZZ servicio… Por defecto NIU.</param>
/// <param name="Quantity">Cantidad (hasta 10 decimales).</param>
/// <param name="UnitPrice">Precio unitario <b>con IGV</b>; en operaciones gratuitas, el valor referencial.</param>
/// <param name="IgvAffectationType">Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto… Por defecto 10.</param>
/// <param name="PercentageDiscount">Descuento del ítem, de 0 a 100.</param>
/// <param name="IcbperTaxable">Si es una bolsa de plástico (la cantidad es el número de bolsas).</param>
/// <param name="SunatProductCode">Catálogo 25, 8 dígitos (opcional).</param>
public sealed record DocumentItemData(
    string Code,
    string Description,
    string UnitOfMeasure,
    decimal Quantity,
    decimal UnitPrice,
    string IgvAffectationType,
    decimal PercentageDiscount,
    bool IcbperTaxable,
    string SunatProductCode)
{
    /// <summary>
    /// Descuento del ítem como importe <b>con IGV</b> (lo que el cliente deja de pagar por la línea); alternativa al
    /// porcentaje, no ambos.
    /// </summary>
    public decimal AmountDiscount { get; init; }
}