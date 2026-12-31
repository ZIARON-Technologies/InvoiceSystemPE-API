namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 02: moneda (ISO 4217). SUNAT remite a la norma ISO; aquí van las de uso habitual.
/// </summary>
public static class Currency
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "02";

    /// <summary>
    /// Define el valor constante Soles.
    /// </summary>
    public const string Soles = "PEN";

    /// <summary>
    /// Define el valor constante Dolares.
    /// </summary>
    public const string Dollars = "USD";

    /// <summary>
    /// Define el valor constante Euros.
    /// </summary>
    public const string Euros = "EUR";

    /// <summary>
    /// Almacena el estado asociado a Soportadas.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Supported = new Dictionary<string, string>
    {
        [Soles] = "Soles",
        [Dollars] = "Dólares americanos",
        [Euros] = "Euros",
    };
}