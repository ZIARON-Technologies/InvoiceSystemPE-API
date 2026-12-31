using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Suscripción de una cuenta a un plan. La vigente es la más reciente; las anteriores son historial.
/// </summary>
public class Suscripcion : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CuentaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short PlanId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public EstadoSuscripcion Estado { get; set; } = EstadoSuscripcion.Prueba;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FinPrueba { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? LimitePruebaComprobantes { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Cuenta Cuenta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Plan Plan { get; set; }

    /// <summary>Condiciones del período pagado, cuando existe.</summary>
    public PeriodoContratado PeriodoContratado { get; set; }
}