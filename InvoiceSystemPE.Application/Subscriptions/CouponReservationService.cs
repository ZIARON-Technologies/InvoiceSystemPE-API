using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Recupera el cupo de los cupones cuyas reservas vencieron sin pago: la orden queda sin descuento y el cupón vuelve a
/// estar disponible. Deja un margen tras el vencimiento para no competir con un pago que llega en el último momento.
/// </summary>
public sealed class CouponReservationService(ICouponRepository couponRepository, TimeProvider clock) : ICouponReservationService
{
    /// <summary>Margen tras el vencimiento de la reserva antes de liberarla.</summary>
    public static readonly TimeSpan Margin = TimeSpan.FromHours(1);

    /// <summary>Reservas que se liberan como máximo en cada pasada.</summary>
    public const int BatchSize = 100;

    /// <summary>Libera las reservas vencidas que correspondan.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cantidad de reservas liberadas.</returns>
    public Task<int> ReleaseExpiredAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return couponRepository.ReleaseExpiredReservationsAsync(now - Margin, BatchSize, now, cancellationToken);
    }
}