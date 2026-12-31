namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Reserva exclusiva del cálculo para renovar un período; aún no representa un cobro.</summary>
public sealed class RenewalReservation : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Autorización que respaldó la reserva.</summary>
    public long RenewalAuthorizationId { get; set; }

    /// <summary>Período que se desea renovar una sola vez.</summary>
    public long SourcePeriodId { get; set; }

    /// <summary>Inicio propuesto del período siguiente.</summary>
    public DateTime ProposedStart { get; set; }

    /// <summary>Fin propuesto del período siguiente.</summary>
    public DateTime ProposedEnd { get; set; }

    /// <summary>Precio vigente antes del descuento.</summary>
    public decimal PeriodPrice { get; set; }

    /// <summary>Descuento aplicable al período.</summary>
    public decimal Discount { get; set; }

    /// <summary>Importe final calculado al reservar.</summary>
    public decimal Amount { get; set; }

    /// <summary>Instante UTC en que se reservó.</summary>
    public DateTime ReservedAt { get; set; }

    /// <summary>Intento único preparado antes del contacto con la pasarela.</summary>
    public long? PaymentAttemptId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }

    /// <summary>Autorización expresa.</summary>
    public RenewalAuthorization RenewalAuthorization { get; set; }

    /// <summary>Período de origen.</summary>
    public SubscriptionPeriod SourcePeriod { get; set; }

    /// <summary>Intento único de pago, si se preparó.</summary>
    public PaymentAttempt PaymentAttempt { get; set; }
}