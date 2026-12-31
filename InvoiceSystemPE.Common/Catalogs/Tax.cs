namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Catálogo 05: tributos.
/// </summary>
public static class Tax
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalog = "05";

    /// <summary>
    /// Define el valor constante Igv.
    /// </summary>
    public const string Igv = "1000";

    /// <summary>
    /// Define el valor constante Ivap.
    /// </summary>
    public const string Ivap = "1016";

    /// <summary>
    /// Define el valor constante Isc.
    /// </summary>
    public const string Isc = "2000";

    /// <summary>
    /// Define el valor constante IncomeTax.
    /// </summary>
    public const string IncomeTax = "3000";

    /// <summary>
    /// Define el valor constante Icbper.
    /// </summary>
    public const string Icbper = "7152";

    /// <summary>
    /// Define el valor constante Exportacion.
    /// </summary>
    public const string Export = "9995";

    /// <summary>
    /// Define el valor constante Gratuito.
    /// </summary>
    public const string Free = "9996";

    /// <summary>
    /// Define el valor constante Exonerado.
    /// </summary>
    public const string Exempt = "9997";

    /// <summary>
    /// Define el valor constante Inafecto.
    /// </summary>
    public const string Nontaxable = "9998";

    /// <summary>
    /// Define el valor constante Otros.
    /// </summary>
    public const string Others = "9999";

    /// <summary>
    /// Nombre del tributo que exige SUNAT en el XML (columna "Nombre" del catálogo 05).
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Name(string code)
    {
        return code switch
        {
            Igv => "IGV",
            Ivap => "IVAP",
            Isc => "ISC",
            IncomeTax => "IR",
            Icbper => "ICBPER",
            Export => "EXP",
            Free => "GRA",
            Exempt => "EXO",
            Nontaxable => "INA",
            Others => "OTROS",
            _ => throw new ArgumentException($"Tributo no reconocido: '{code}'.", nameof(code))
        };
    }

    /// <summary>
    /// Código internacional del tributo (columna "Código internacional" del catálogo 05).
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string InternationalCode(string code)
    {
        return code switch
        {
            Igv or Ivap or Exempt => "VAT",
            Isc => "EXC",
            IncomeTax => "TOX",
            Export or Free or Nontaxable => "FRE",
            Icbper or Others => "OTH",
            _ => throw new ArgumentException($"Tributo no reconocido: '{code}'.", nameof(code))
        };
    }
}