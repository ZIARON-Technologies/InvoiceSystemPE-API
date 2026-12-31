namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Solicitud pendiente de contratar un plan; conserva el precio consultado sin activar la suscripción.</summary>
public sealed class SubscriptionOrder : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador que puede utilizar el cliente.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta que solicita la contratación.</summary>
    public int AccountId { get; set; }

    /// <summary>Plan solicitado.</summary>
    public short PlanId { get; set; }

    /// <summary>Código del plan registrado al crear la orden.</summary>
    public string PlanCode { get; set; }

    /// <summary>Nombre del plan registrado al crear la orden.</summary>
    public string PlanName { get; set; }

    /// <summary>Ciclo solicitado, según el contrato comercial.</summary>
    public string Cycle { get; set; }

    /// <summary>Importe en soles calculado por el servidor.</summary>
    public decimal Amount { get; set; }

    /// <summary>Propuesta personalizada aceptada que origina la orden, cuando corresponde.</summary>
    public long? CustomProposalId { get; set; }

    /// <summary>Propuesta comercial de origen.</summary>
    public CustomPlanProposal CustomProposal { get; set; }

    /// <summary>Período pagado de origen, cuando la solicitud corresponde a un cambio.</summary>
    public long? SourcePeriodId { get; set; }

    /// <summary>Indica que el nuevo período se solicita para el final del período vigente.</summary>
    public bool? ChangeOnFinish { get; set; }

    /// <summary>Inicio propuesto y aún no confirmado del período de destino.</summary>
    public DateTime? ProposedStart { get; set; }

    /// <summary>Fin propuesto y aún no confirmado del período de destino.</summary>
    public DateTime? ProposedEnd { get; set; }

    /// <summary>Crédito calculado para la parte no consumida.</summary>
    public decimal? ProposedCredit { get; set; }

    /// <summary>Descuento promocional del período de destino, independiente del crédito.</summary>
    public decimal? PromoDiscount { get; set; }

    /// <summary>Costo proporcional o completo del período de destino.</summary>
    public decimal? ProposedCost { get; set; }

    /// <summary>Vencimiento UTC exclusivo de la cotización del cambio.</summary>
    public DateTime? QuoteExpiresAt { get; set; }

    /// <summary>Precio completo del período de destino al cotizar.</summary>
    public decimal? ProposedPeriodPrice { get; set; }

    /// <summary>Propietario que aceptó las condiciones del cambio.</summary>
    public Guid? ChangeAcceptedBy { get; set; }

    /// <summary>Instante UTC de aceptación expresa.</summary>
    public DateTime? ChangeAcceptedAt { get; set; }

    /// <summary>Límite de empresas aceptado al crear la orden.</summary>
    public int? MaxCompanies { get; set; }

    /// <summary>Límite de usuarios aceptado al crear la orden.</summary>
    public int? MaxUsers { get; set; }

    /// <summary>Límite mensual de comprobantes aceptado al crear la orden.</summary>
    public int? MaxMonthlyDocuments { get; set; }

    /// <summary>Acceso a la API incluido al crear la orden.</summary>
    public bool AllowsApi { get; set; }

    /// <summary>Clave única del intento de creación dentro de la cuenta.</summary>
    public Guid IdempotencyKey { get; set; }

    /// <summary>Cuenta propietaria de la orden.</summary>
    public Account Account { get; set; }

    /// <summary>Plan asociado a la orden.</summary>
    public SubscriptionPlan Plan { get; set; }
}