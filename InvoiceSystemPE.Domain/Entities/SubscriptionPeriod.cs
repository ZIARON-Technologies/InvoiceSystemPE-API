using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Fotografía del período contratado al aplicar un pago verificado.</summary>
public sealed class SubscriptionPeriod : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Pago que financió el período.</summary>
    public long? VerifiedPaymentId { get; set; }

    /// <summary>Voucher aprobado que financió el período, cuando no corresponde a una pasarela.</summary>
    public long? TransferVoucherId { get; set; }

    /// <summary>Orden aceptada que originó un período sin importe a pagar, por cambio o cupón.</summary>
    public long? ChangeOrderWithoutChargeId { get; set; }

    /// <summary>Propuesta negociada que originó el período, si corresponde.</summary>
    public long? CustomProposalId { get; set; }

    /// <summary>Propuesta negociada del período.</summary>
    public CustomPlanProposal CustomProposal { get; set; }

    /// <summary>Suscripción creada para el período.</summary>
    public int SubscriptionId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Código del plan acordado.</summary>
    public string PlanCode { get; set; }

    /// <summary>Nombre del plan acordado.</summary>
    public string PlanName { get; set; }

    /// <summary>Ciclo contratado.</summary>
    public BillingCycle Cycle { get; set; }

    /// <summary>Importe pagado.</summary>
    public decimal Amount { get; set; }

    /// <summary>Valor total acreditable al inicio, incluido el crédito transferido de otro período.</summary>
    public decimal? ValueForCredit { get; set; }

    /// <summary>Precio de referencia del ciclo completo al contratar.</summary>
    public decimal? CycleReferencePrice { get; set; }

    /// <summary>Moneda pagada.</summary>
    public string Currency { get; set; }

    /// <summary>Límite de empresas contratado; nulo indica que no tiene límite.</summary>
    public int? MaxCompanies { get; set; }

    /// <summary>Límite de usuarios contratado; nulo indica que no tiene límite.</summary>
    public int? MaxUsers { get; set; }

    /// <summary>Límite mensual de comprobantes contratado; nulo indica que no tiene límite.</summary>
    public int? MaxMonthlyDocuments { get; set; }

    /// <summary>Indica si el período incluye acceso a la API pública.</summary>
    public bool AllowsApi { get; set; }

    /// <summary>Impide nuevas operaciones sujetas al plan mientras se revisa una incidencia de pago.</summary>
    public bool BlockedByPayment { get; set; }

    /// <summary>Instante UTC de inicio incluido.</summary>
    public DateTime Start { get; set; }

    /// <summary>Instante UTC de finalización excluido.</summary>
    public DateTime End { get; set; }

    /// <summary>Pago verificado de origen.</summary>
    public VerifiedPayment VerifiedPayment { get; set; }

    /// <summary>Voucher aprobado asociado al período.</summary>
    public TransferVoucher TransferVoucher { get; set; }

    /// <summary>Orden que respalda el período sin cobro.</summary>
    public SubscriptionOrder ChangeOrderWithoutCharge { get; set; }

    /// <summary>Suscripción del período.</summary>
    public Subscription Subscription { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }
}