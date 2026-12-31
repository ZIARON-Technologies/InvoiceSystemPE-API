using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persiste reglas promocionales y sus cambios auditados.</summary>
public interface ICouponRepository
{
    /// <summary>Lista promociones, incluso desactivadas.</summary>
    Task<IReadOnlyList<PromoCoupon>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Consulta una regla elegible y con cupos; no reserva una redención.</summary>
    Task<PromoCoupon> GetAvailableAsync(string code, int accountId, string planCode, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Reserva un uso y crea su orden atómicamente o devuelve la reserva idempotente.</summary>
    Task<CouponRedemption> ReserveOrderAsync(CouponReservationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Libera una reserva propia solo si no existe intento de pago ni voucher.</summary>
    Task<bool> ReleaseReservationAsync(int accountId, Guid ownerId, Guid orderId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Libera reservas vencidas antes de <paramref name="expiredBeforeOf"/> cuyas órdenes no tienen pagos en curso (sin
    /// intentos o solo cerrados sin pago) ni vouchers pendientes o aprobados, para devolver el cupo del cupón.
    /// </summary>
    /// <returns>Cantidad de reservas liberadas.</returns>
    Task<int> ReleaseExpiredReservationsAsync(DateTime expiredBeforeOf, int max, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Indica si la orden tiene una reserva promocional, incluso si se liberó.</summary>
    Task<bool> OrderHasCouponAsync(long orderId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el desglose de una reserva de una cuenta y orden.</summary>
    Task<CouponRedemption> GetReservationAsync(int accountId, long orderId, CancellationToken cancellationToken = default);

    /// <summary>Busca la promoción aplicada al período y sus renovaciones consecutivas del mismo plan.</summary>
    Task<PeriodPromotion> GetPeriodPromotionAsync(int accountId, long periodId, CancellationToken cancellationToken = default);

    /// <summary>Crea un cupón y registra la auditoría; devuelve falso ante código repetido o destino inválido.</summary>
    Task<bool> CreateAsync(PromoCoupon coupon, string planCode, Guid? publicAccount, AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>Desactiva sin eliminar el historial.</summary>
    Task<bool> DeactivateAsync(Guid publicId, AuditLog audit, CancellationToken cancellationToken = default);
}