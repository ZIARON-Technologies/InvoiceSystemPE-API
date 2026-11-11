using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Suscripción de una cuenta a un plan. La vigente es la más reciente; las anteriores son historial.</summary>
public class Suscripcion : EntidadAuditable
{
    public int Id { get; set; }
    public int CuentaId { get; set; }
    public short PlanId { get; set; }
    public EstadoSuscripcion Estado { get; set; } = EstadoSuscripcion.Prueba;
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public DateTime? FinPrueba { get; set; }
    public int? LimitePruebaComprobantes { get; set; }

    public Cuenta Cuenta { get; set; } = null!;
    public Plan Plan { get; set; } = null!;
}