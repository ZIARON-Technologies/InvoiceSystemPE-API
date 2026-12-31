namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Parámetros que dependen de la empresa y de la fecha de emisión; no van fijos en el código.
/// </summary>
/// <param name="IgvPercentage">Tasa del IGV en porcentaje: 18 o 10.5.</param>
/// <param name="IcbperPerBag">Monto del ICBPER por bolsa vigente en la fecha de emisión.</param>
/// <param name="PercentageGlobalDiscount">Descuento global que afecta la base imponible, de 0 a 100.</param>
public sealed record CalculationParameters(
    decimal IgvPercentage,
    decimal IcbperPerBag = 0m,
    decimal PercentageGlobalDiscount = 0m);