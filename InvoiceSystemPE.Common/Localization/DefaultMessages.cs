using System.Reflection;

namespace InvoiceSystemPE.Common.Localization;

/// <summary>
/// Mensajes en el idioma por defecto tal como los emite el código (<see cref="AppResponseMessages"/>), por clave estable
/// <c>Categoría.Campo</c>. Sirve para saber si un mensaje salió tal cual del código y así reemplazarlo por su traducción
/// de la base; no es una fuente de textos: los textos se leen de la tabla <c>Localization.TextTranslation</c>.
/// </summary>
public static class DefaultMessages
{
    /// <summary>
    /// Categorías internas: registros técnicos, plantillas XML/SOAP, soporte y textos de los documentos fiscales.
    /// </summary>
    private static readonly HashSet<string> InternalCategories =
    [
        with(StringComparer.Ordinal),
        "TechnicalErrors",
        "TechnicalLogs",
        "TechnicalTemplates",
        "SoapTemplates",
        "SupportMessages",
        "ApiDocumentation",
        "DocumentLabels",
        "DocumentNotices",
    ];

    /// <summary>
    /// Mensajes traducibles por clave, armados una sola vez.
    /// </summary>
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Messages = new(Build);

    /// <summary>
    /// Mensajes traducibles por clave (áreas <c>api</c> y <c>email</c>).
    /// </summary>
    public static IReadOnlyDictionary<string, string> All => Messages.Value;

    /// <summary>
    /// Recorre las constantes de texto de <see cref="AppResponseMessages"/>, salvo las categorías internas.
    /// </summary>
    /// <returns>Los mensajes por clave.</returns>
    private static Dictionary<string, string> Build()
    {
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var category in typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public))
        {
            if (InternalCategories.Contains(category.Name))
            {
                continue;
            }

            foreach (var field in category.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string) && field.GetRawConstantValue() is string message)
                {
                    messages[$"{category.Name}.{field.Name}"] = message;
                }
            }
        }

        return messages;
    }
}