namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Idioma disponible para los usuarios.
/// </summary>
/// <param name="Code">Código BCP 47 ("es-PE").</param>
/// <param name="Name">Nombre del idioma en su propio idioma.</param>
/// <param name="IsDefault">Indica si es el idioma por defecto.</param>
public sealed record LanguageOption(string Code, string Name, bool IsDefault);