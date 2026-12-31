namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Reglas del código de producto SUNAT (catálogo N.° 25, clasificador UNSPSC de 8 dígitos) que no dependen del catálogo.
/// Los códigos y sus descripciones están en la tabla <c>Catalog.SunatProduct</c> (<c>ISunatProductRepository</c>).
/// En facturas, boletas y notas el código es opcional, pero si se envía debe ser válido:
/// SUNAT lo observa hoy y lo rechazará (ERR-3496) desde el 01/01/2027.
/// </summary>
public static class SunatProductCodes
{
    /// <summary>
    /// Código genérico "sin clasificar", que SUNAT acepta sin buscarlo en el catálogo.
    /// </summary>
    public const string WithoutClassify = "00000000";

    /// <summary>
    /// Código genérico "otros", que SUNAT acepta sin buscarlo en el catálogo.
    /// </summary>
    public const string Others = "99999999";

    /// <summary>
    /// Comprueba el formato que exige SUNAT, sin consultar el catálogo: 8 dígitos y al menos a nivel de clase.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool HasValidFormat(string code)
    {
        return code is { Length: 8 } && code.All(char.IsAsciiDigit)
        && (code is WithoutClassify or Others || !code.EndsWith("0000", StringComparison.Ordinal));
    }
}