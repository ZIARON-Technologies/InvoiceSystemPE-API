namespace InvoiceSystemPE.Common.Localization;

/// <summary>
/// Áreas de los textos traducidos (decisión 29): <c>api</c> para los mensajes de la API, <c>email</c> para los correos y
/// <c>ui</c> para la interfaz. Los textos viven en la tabla <c>Localization.TextTranslation</c>; su carga inicial está en
/// <c>database/seed/05-localization.sql</c>.
/// </summary>
public static class TextAreas
{
    /// <summary>
    /// Área de los mensajes de la API.
    /// </summary>
    public const string Api = "api";

    /// <summary>
    /// Área de los correos.
    /// </summary>
    public const string Email = "email";

    /// <summary>
    /// Área de los textos de la interfaz (claves que empiezan con <c>ui.</c>).
    /// </summary>
    public const string Ui = "ui";

    /// <summary>
    /// Categorías de <see cref="AppResponseMessages"/> que van en los correos.
    /// </summary>
    private static readonly HashSet<string> EmailCategories =
    [
        with(StringComparer.Ordinal),
        "EmailBody",
        "EmailContent",
        "EmailTemplates",
        "NotificationEmail",
    ];

    /// <summary>
    /// Indica si el área existe.
    /// </summary>
    /// <param name="area">Valor de entrada 'area'.</param>
    /// <returns><c>true</c> si es <c>api</c>, <c>email</c> o <c>ui</c>.</returns>
    public static bool IsValid(string area)
    {
        return area is Api or Email or Ui;
    }

    /// <summary>
    /// Área a la que pertenece una clave de texto.
    /// </summary>
    /// <param name="key">Valor de entrada 'key'.</param>
    /// <returns>El área de la clave; <c>api</c> si no es de correo ni de interfaz.</returns>
    public static string AreaOf(string key)
    {
        if (key is null)
        {
            return Api;
        }

        if (key.StartsWith(Ui + ".", StringComparison.Ordinal))
        {
            return Ui;
        }

        return EmailCategories.Contains(key.Split('.', 2)[0]) ? Email : Api;
    }
}