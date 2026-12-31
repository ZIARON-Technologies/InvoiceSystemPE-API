namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Contenido de un <see cref="TextEntry"/> en un <see cref="Language"/>. La carga inicial solo agrega lo que falta:
/// nunca pisa un texto editado en la base.
/// </summary>
public class TextTranslation : AuditableEntity
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Texto al que pertenece.
    /// </summary>
    public int TextEntryId { get; set; }

    /// <summary>
    /// Texto al que pertenece.
    /// </summary>
    public TextEntry TextEntry { get; set; }

    /// <summary>
    /// Idioma de la traducción.
    /// </summary>
    public short LanguageId { get; set; }

    /// <summary>
    /// Idioma de la traducción.
    /// </summary>
    public Language Language { get; set; }

    /// <summary>
    /// Contenido del texto; puede llevar marcadores como <c>{0}</c>.
    /// </summary>
    public string Value { get; set; }
}