namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Plan comercial: define los límites de una cuenta.
/// </summary>
public class SubscriptionPlan : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Name { get; set; }

    /// <summary>Precio mensual en soles; cero durante el período de prueba.</summary>
    public decimal MonthlyPrice { get; set; }

    /// <summary>Precio anual en soles; contempla el descuento por pago adelantado.</summary>
    public decimal AnnualPrice { get; set; }

    /// <summary>Texto comercial breve que se muestra al comparar planes.</summary>
    public string Description { get; set; }

    /// <summary>Orden de presentación en la pantalla comercial.</summary>
    public short Order { get; set; }

    /// <summary>Indica el plan recomendado para la mayoría de negocios.</summary>
    public bool Recommended { get; set; }

    /// <summary>
    /// null = sin límite.
    /// </summary>
    public int? MaxCompanies { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? MaxUsers { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? MaxMonthlyDocuments { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool AllowsApi { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>Beneficios visibles del plan.</summary>
    public ICollection<PlanBenefit> Benefits { get; set; } = [];

    /// <summary>
    /// Nombre, descripción y beneficios en otros idiomas.
    /// </summary>
    public ICollection<PlanTranslation> Translations { get; set; } = [];
}