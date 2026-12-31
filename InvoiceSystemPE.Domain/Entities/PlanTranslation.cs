namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Nombre, descripción y beneficios de un plan en un idioma distinto del idioma por defecto. Los textos del idioma
/// por defecto están en el propio plan (<see cref="SubscriptionPlan"/>) y en <see cref="PlanBenefit"/>.
/// </summary>
public class PlanTranslation : AuditableEntity
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Plan traducido.
    /// </summary>
    public short PlanId { get; set; }

    /// <summary>
    /// Idioma de la traducción.
    /// </summary>
    public short LanguageId { get; set; }

    /// <summary>
    /// Nombre del plan en este idioma.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Descripción del plan en este idioma.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Plan traducido.
    /// </summary>
    public SubscriptionPlan Plan { get; set; }

    /// <summary>
    /// Idioma de la traducción.
    /// </summary>
    public Language Language { get; set; }

    /// <summary>
    /// Beneficios del plan en este idioma, en orden.
    /// </summary>
    public ICollection<PlanTranslationBenefit> Benefits { get; set; } = [];
}