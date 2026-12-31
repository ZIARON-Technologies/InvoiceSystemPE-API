using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Aplica un pago a la cuenta con una transición transaccional e idempotente.</summary>
public interface IPaymentApplicationRepository
{
    /// <summary>Aplica una propuesta gratuita aceptada sin registrar un pago.</summary>
    Task<SubscriptionPeriod> ApplyFreeProposalAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Activa un período desde prueba o devuelve el período ya aplicado; null si requiere conciliación.</summary>
    Task<SubscriptionPeriod> ApplyFromTestAsync(int accountId, long paymentId, DateTime startUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica un pago verificado a un cambio aceptado o lo deja para conciliación.</summary>
    Task<SubscriptionPeriod> ApplyChangeAsync(int accountId, long paymentId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica de forma idempotente un cambio aceptado cuyo importe sea cero.</summary>
    Task<SubscriptionPeriod> ApplyChangeWithoutChargeAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Activa de forma idempotente una orden cuyo cupón cubre el importe íntegro.</summary>
    Task<SubscriptionPeriod> ApplyCouponWithoutChargeAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Registra una incidencia confirmada por el proveedor y suspende el período si corresponde.</summary>
    Task<bool> RegisterIncidentAsync(GatewayCharge charge, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Registra la revisión administrativa sin alterar el bloqueo del período.</summary>
    Task<bool> RegisterReviewAsync(Guid paymentId, int operatorId, string reason, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Levanta el bloqueo de los períodos vigentes de una cuenta cuando todas sus incidencias de pago ya fueron
    /// revisadas. Devuelve cuántos períodos se rehabilitaron (cero si no correspondía).
    /// </summary>
    Task<int> ReinstatePeriodsAsync(Guid accountId, int operatorId, string reason, DateTime nowUtc, CancellationToken cancellationToken = default);
}