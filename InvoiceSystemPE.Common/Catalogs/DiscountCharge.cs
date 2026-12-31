namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 53: cargos, descuentos y otras deducciones.
/// </summary>
public static class DiscountCharge
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "53";

    /// <summary>
    /// Define el valor constante ItemDiscountAffectsBase.
    /// </summary>
    public const string ItemDiscountAffectsBase = "00";

    /// <summary>
    /// Define el valor constante NotItemDiscountAffectsBase.
    /// </summary>
    public const string NotItemDiscountAffectsBase = "01";

    /// <summary>
    /// Define el valor constante GlobalDiscountAffectsBase.
    /// </summary>
    public const string GlobalDiscountAffectsBase = "02";

    /// <summary>
    /// Define el valor constante NotGlobalDiscountAffectsBase.
    /// </summary>
    public const string NotGlobalDiscountAffectsBase = "03";

    /// <summary>
    /// Descuento global por anticipos gravados (afecta la base del IGV).
    /// </summary>
    public const string TaxablePrepayment = "04";

    /// <summary>
    /// Descuento global por anticipos exonerados.
    /// </summary>
    public const string ExemptPrepayment = "05";

    /// <summary>
    /// Descuento global por anticipos inafectos.
    /// </summary>
    public const string NontaxablePrepayment = "06";

    /// <summary>
    /// Percepción venta interna (2%).
    /// </summary>
    public const string InternalSalePerception = "51";

    /// <summary>
    /// Percepción a la adquisición de combustible (1%).
    /// </summary>
    public const string FuelPerception = "52";

    /// <summary>
    /// Percepción al agente de percepción con tasa especial (0.5%).
    /// </summary>
    public const string SpecialRatePerception = "53";

    /// <summary>
    /// Retención del IGV (3%).
    /// </summary>
    public const string IgvWithholding = "62";

    /// <summary>
    /// Define el valor constante TipsUsageSurcharge.
    /// </summary>
    public const string TipsUsageSurcharge = "46";
}