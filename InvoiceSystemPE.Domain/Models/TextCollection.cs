namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Textos de un área en un idioma, con una versión que cambia cuando cambia algún texto.
/// </summary>
/// <param name="Language">Código BCP 47 del idioma.</param>
/// <param name="Version">Huella del contenido, para la caché del navegador.</param>
/// <param name="Texts">Textos por clave; si falta una traducción, trae el texto del idioma por defecto.</param>
public sealed record TextCollection(string Language, string Version, IReadOnlyDictionary<string, string> Texts);