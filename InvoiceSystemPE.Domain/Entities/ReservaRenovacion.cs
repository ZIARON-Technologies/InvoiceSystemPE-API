namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Reserva exclusiva del cálculo para renovar un período; aún no representa un cobro.</summary>
public sealed class ReservaRenovacion : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Autorización que respaldó la reserva.</summary>
    public long AutorizacionRenovacionId { get; set; }

    /// <summary>Período que se desea renovar una sola vez.</summary>
    public long PeriodoOrigenId { get; set; }

    /// <summary>Inicio propuesto del período siguiente.</summary>
    public DateTime InicioPropuesto { get; set; }

    /// <summary>Fin propuesto del período siguiente.</summary>
    public DateTime FinPropuesto { get; set; }

    /// <summary>Precio vigente antes del descuento.</summary>
    public decimal PrecioPeriodo { get; set; }

    /// <summary>Descuento aplicable al período.</summary>
    public decimal Descuento { get; set; }

    /// <summary>Importe final calculado al reservar.</summary>
    public decimal Importe { get; set; }

    /// <summary>Instante UTC en que se reservó.</summary>
    public DateTime ReservadaEl { get; set; }

    /// <summary>Intento único preparado antes del contacto con la pasarela.</summary>
    public long? IntentoPagoId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }

    /// <summary>Autorización expresa.</summary>
    public AutorizacionRenovacion AutorizacionRenovacion { get; set; }

    /// <summary>Período de origen.</summary>
    public PeriodoContratado PeriodoOrigen { get; set; }

    /// <summary>Intento único de pago, si se preparó.</summary>
    public IntentoPago IntentoPago { get; set; }
}