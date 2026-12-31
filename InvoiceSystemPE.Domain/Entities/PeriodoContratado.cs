using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Fotografía del período contratado al aplicar un pago verificado.</summary>
public sealed class PeriodoContratado : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Pago que financió el período.</summary>
    public long? PagoVerificadoId { get; set; }

    /// <summary>Voucher aprobado que financió el período, cuando no corresponde a una pasarela.</summary>
    public long? VoucherTransferenciaId { get; set; }

    /// <summary>Orden aceptada que originó un período sin importe a pagar, por cambio o cupón.</summary>
    public long? OrdenCambioSinCobroId { get; set; }

    /// <summary>Propuesta negociada que originó el período, si corresponde.</summary>
    public long? PropuestaPersonalizadaId { get; set; }

    /// <summary>Propuesta negociada del período.</summary>
    public PropuestaPlanPersonalizado PropuestaPersonalizada { get; set; }

    /// <summary>Suscripción creada para el período.</summary>
    public int SuscripcionId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Código del plan acordado.</summary>
    public string CodigoPlan { get; set; }

    /// <summary>Nombre del plan acordado.</summary>
    public string NombrePlan { get; set; }

    /// <summary>Ciclo contratado.</summary>
    public CicloFacturacion Ciclo { get; set; }

    /// <summary>Importe pagado.</summary>
    public decimal Importe { get; set; }

    /// <summary>Valor total acreditable al inicio, incluido el crédito transferido de otro período.</summary>
    public decimal? ValorParaCredito { get; set; }

    /// <summary>Precio de referencia del ciclo completo al contratar.</summary>
    public decimal? PrecioReferenciaCiclo { get; set; }

    /// <summary>Moneda pagada.</summary>
    public string Moneda { get; set; }

    /// <summary>Límite de empresas contratado; nulo indica que no tiene límite.</summary>
    public int? MaxEmpresas { get; set; }

    /// <summary>Límite de usuarios contratado; nulo indica que no tiene límite.</summary>
    public int? MaxUsuarios { get; set; }

    /// <summary>Límite mensual de comprobantes contratado; nulo indica que no tiene límite.</summary>
    public int? MaxComprobantesMes { get; set; }

    /// <summary>Indica si el período incluye acceso a la API pública.</summary>
    public bool PermiteApi { get; set; }

    /// <summary>Impide nuevas operaciones sujetas al plan mientras se revisa una incidencia de pago.</summary>
    public bool BloqueadoPorPago { get; set; }

    /// <summary>Instante UTC de inicio incluido.</summary>
    public DateTime Inicio { get; set; }

    /// <summary>Instante UTC de finalización excluido.</summary>
    public DateTime Fin { get; set; }

    /// <summary>Pago verificado de origen.</summary>
    public PagoVerificado PagoVerificado { get; set; }

    /// <summary>Voucher aprobado asociado al período.</summary>
    public VoucherTransferencia VoucherTransferencia { get; set; }

    /// <summary>Orden que respalda el período sin cobro.</summary>
    public OrdenContratacion OrdenCambioSinCobro { get; set; }

    /// <summary>Suscripción del período.</summary>
    public Suscripcion Suscripcion { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }
}