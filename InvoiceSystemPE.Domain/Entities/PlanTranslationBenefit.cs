namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Beneficio de un plan en el idioma de su traducción.
/// </summary>
public class PlanTranslationBenefit
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Traducción a la que pertenece.
    /// </summary>
    public int TranslationId { get; set; }

    /// <summary>
    /// Orden del beneficio en la lista.
    /// </summary>
    public short Order { get; set; }

    /// <summary>
    /// Texto del beneficio.
    /// </summary>
    public string Text { get; set; }

    /// <summary>
    /// Traducción a la que pertenece.
    /// </summary>
    public PlanTranslation Translation { get; set; }
}