using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Oferta comercial inmutable; su aceptación no implica contratación ni cobro.</summary>
public sealed class CustomPlanProposal
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la propuesta.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Solicitud que origina la propuesta.</summary>
    public long RequestId { get; set; }

    /// <summary>Plan del catálogo que sirve de base a la contratación.</summary>
    public short BasePlanId { get; set; }

    /// <summary>Código del plan base al publicar la propuesta.</summary>
    public string BasePlanCode { get; set; }

    /// <summary>Nombre del plan base al publicar la propuesta.</summary>
    public string BasePlanName { get; set; }

    /// <summary>Precio por ciclo.</summary>
    public decimal Price { get; set; }

    /// <summary>Precio de renovación por ciclo; nulo indica que la propuesta no autoriza renovaciones automáticas.</summary>
    public decimal? RenewalPrice { get; set; }

    /// <summary>Moneda de la propuesta.</summary>
    public string Currency { get; set; }

    /// <summary>Frecuencia de facturación.</summary>
    public BillingCycle Cycle { get; set; }

    /// <summary>Límite de empresas; nulo indica ilimitado.</summary>
    public int? MaxCompanies { get; set; }

    /// <summary>Límite de usuarios; nulo indica ilimitado.</summary>
    public int? MaxUsers { get; set; }

    /// <summary>Límite mensual de comprobantes; nulo indica ilimitado.</summary>
    public int? MaxDocuments { get; set; }

    /// <summary>Habilita el beneficio de API pública.</summary>
    public bool AllowsApi { get; set; }

    /// <summary>Descripción de las condiciones comerciales.</summary>
    public string Terms { get; set; }

    /// <summary>Fecha UTC de vencimiento para aceptar.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Fecha UTC de creación.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Operador que publicó la propuesta.</summary>
    public Guid CreatedBy { get; set; }

    /// <summary>Versión correlativa dentro de la solicitud.</summary>
    public int Version { get; set; }

    /// <summary>Instante UTC de sustitución por una propuesta posterior.</summary>
    public DateTime? ReplacedAt { get; set; }

    /// <summary>Fecha UTC en que el titular la aceptó.</summary>
    public DateTime? AcceptedAt { get; set; }

    /// <summary>Titular que aceptó la propuesta.</summary>
    public Guid? AcceptedBy { get; set; }

    /// <summary>Plan base de catálogo.</summary>
    public SubscriptionPlan BasePlan { get; set; }

    /// <summary>Solicitud de origen.</summary>
    public CustomPlanRequest Request { get; set; }
}