namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Idioma disponible para los textos de la aplicación (BCP 47: <c>es-PE</c>, <c>en-US</c>).
/// </summary>
public class Language : AuditableEntity
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Código BCP 47 del idioma ("es-PE").
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Nombre del idioma en ese mismo idioma ("Español (Perú)").
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Indica si es el idioma por defecto (se usa cuando falta una traducción).
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Indica si el idioma se ofrece a los usuarios.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Traducciones en este idioma.
    /// </summary>
    public ICollection<TextTranslation> Translations { get; set; } = [];
}