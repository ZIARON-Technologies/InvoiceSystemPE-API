namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Texto de la aplicación identificado por una clave estable ("BusinessErrors.NotFound038", "ui.menu.documents").
/// Su contenido en cada idioma está en <see cref="TextTranslation"/> y se edita en la base sin desplegar.
/// </summary>
public class TextEntry : AuditableEntity
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Clave estable del texto.
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// Dónde se usa: <c>api</c> (mensajes de la API), <c>email</c> (correos) o <c>ui</c> (pantallas).
    /// </summary>
    public string Area { get; set; }

    /// <summary>
    /// Contenido del texto en cada idioma.
    /// </summary>
    public ICollection<TextTranslation> Translations { get; set; } = [];
}