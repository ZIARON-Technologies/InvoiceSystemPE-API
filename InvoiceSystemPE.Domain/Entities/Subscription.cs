using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Suscripción de una cuenta a un plan. La vigente es la más reciente; las anteriores son historial.
/// </summary>
public class Subscription : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccountId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short PlanId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Test;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? TestEnd { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? DocumentTestLimit { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Account Account { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SubscriptionPlan Plan { get; set; }

    /// <summary>Condiciones del período pagado, cuando existe.</summary>
    public SubscriptionPeriod SubscriptionPeriod { get; set; }
}