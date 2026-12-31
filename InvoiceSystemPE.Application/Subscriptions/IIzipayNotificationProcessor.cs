using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Procesa notificaciones (IPN) de Izipay.</summary>
public interface IIzipayNotificationProcessor
{
    /// <summary>
    /// Verifica, correlaciona y, si corresponde, registra el pago y aplica el período. Repetir la misma notificación no
    /// repite nada (idempotente por intento y por transacción).
    /// </summary>
    /// <param name="notification">Notificación recibida.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó un pago registrado; falso si se descartó sin error (no aplica, rechazada o no coincide).</returns>
    Task<ApiResponse<bool>> ProcessAsync(ReceivedIzipayNotification notification, CancellationToken cancellationToken = default);
}