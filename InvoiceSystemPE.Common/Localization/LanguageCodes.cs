namespace InvoiceSystemPE.Common.Localization;

/// <summary>
/// Idioma por defecto y búsqueda del idioma pedido entre los disponibles (decisión 29). Los idiomas disponibles están en
/// la tabla <c>Localization.Language</c>.
/// </summary>
public static class LanguageCodes
{
    /// <summary>
    /// Idioma que se usa cuando no se pide otro o falta una traducción: español de Perú, también el de los documentos
    /// fiscales (PDF y XML).
    /// </summary>
    public const string Default = "es-PE";

    /// <summary>
    /// Idioma disponible que corresponde al pedido: primero el código exacto (sin distinguir mayúsculas) y luego el mismo
    /// idioma de otra región (por ejemplo <c>en</c> o <c>en-GB</c> toman <c>en-US</c>).
    /// </summary>
    /// <param name="requested">Valor de entrada 'requested'.</param>
    /// <param name="available">Códigos BCP 47 de los idiomas activos.</param>
    /// <returns>El código disponible, o <c>null</c> si no hay ninguno del mismo idioma.</returns>
    public static string Match(string requested, IEnumerable<string> available)
    {
        if (string.IsNullOrWhiteSpace(requested) || available is null)
        {
            return null;
        }

        var codes = available.ToList();
        var code = requested.Trim();
        var exact = codes.Find(c => string.Equals(c, code, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        var language = code.Split('-', 2)[0] + "-";

        return codes.Find(c => c.StartsWith(language, StringComparison.OrdinalIgnoreCase));
    }
}