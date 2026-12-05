namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Solicitud pendiente de contratar un plan; conserva el precio consultado sin activar la suscripción.</summary>
public sealed class OrdenContratacion : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador que puede utilizar el cliente.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta que solicita la contratación.</summary>
    public int CuentaId { get; set; }

    /// <summary>Plan solicitado.</summary>
    public short PlanId { get; set; }

    /// <summary>Código del plan registrado al crear la orden.</summary>
    public string CodigoPlan { get; set; }

    /// <summary>Nombre del plan registrado al crear la orden.</summary>
    public string NombrePlan { get; set; }

    /// <summary>Ciclo solicitado, según el contrato comercial.</summary>
    public string Ciclo { get; set; }

    /// <summary>Importe en soles calculado por el servidor.</summary>
    public decimal Importe { get; set; }

    /// <summary>Propuesta personalizada aceptada que origina la orden, cuando corresponde.</summary>
    public long? PropuestaPersonalizadaId { get; set; }

    /// <summary>Propuesta comercial de origen.</summary>
    public PropuestaPlanPersonalizado PropuestaPersonalizada { get; set; }

    /// <summary>Período pagado de origen, cuando la solicitud corresponde a un cambio.</summary>
    public long? PeriodoOrigenId { get; set; }

    /// <summary>Indica que el nuevo período se solicita para el final del período vigente.</summary>
    public bool? CambioAlFinalizar { get; set; }

    /// <summary>Inicio propuesto y aún no confirmado del período de destino.</summary>
    public DateTime? InicioPropuesto { get; set; }

    /// <summary>Fin propuesto y aún no confirmado del período de destino.</summary>
    public DateTime? FinPropuesto { get; set; }

    /// <summary>Crédito calculado para la parte no consumida.</summary>
    public decimal? CreditoPropuesto { get; set; }

    /// <summary>Descuento promocional del período de destino, independiente del crédito.</summary>
    public decimal? DescuentoPromocional { get; set; }

    /// <summary>Costo proporcional o completo del período de destino.</summary>
    public decimal? CostoPropuesto { get; set; }

    /// <summary>Vencimiento UTC exclusivo de la cotización del cambio.</summary>
    public DateTime? CotizacionVenceEl { get; set; }

    /// <summary>Precio completo del período de destino al cotizar.</summary>
    public decimal? PrecioPeriodoPropuesto { get; set; }

    /// <summary>Propietario que aceptó las condiciones del cambio.</summary>
    public Guid? CambioAceptadoPor { get; set; }

    /// <summary>Instante UTC de aceptación expresa.</summary>
    public DateTime? CambioAceptadoEl { get; set; }

    /// <summary>Límite de empresas aceptado al crear la orden.</summary>
    public int? MaxEmpresas { get; set; }

    /// <summary>Límite de usuarios aceptado al crear la orden.</summary>
    public int? MaxUsuarios { get; set; }

    /// <summary>Límite mensual de comprobantes aceptado al crear la orden.</summary>
    public int? MaxComprobantesMes { get; set; }

    /// <summary>Acceso a la API incluido al crear la orden.</summary>
    public bool PermiteApi { get; set; }

    /// <summary>Clave única del intento de creación dentro de la cuenta.</summary>
    public Guid ClaveIdempotencia { get; set; }

    /// <summary>Cuenta propietaria de la orden.</summary>
    public Cuenta Cuenta { get; set; }

    /// <summary>Plan asociado a la orden.</summary>
    public Plan Plan { get; set; }
}