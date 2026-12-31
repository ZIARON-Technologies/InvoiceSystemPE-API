using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Prepara sesiones de prueba de Izipay para órdenes iniciales, con cupón, cambios de plan aceptados y propuestas
/// personalizadas, con las mismas comprobaciones del checkout. No acredita pagos: eso solo ocurre al procesar una
/// notificación firmada (<see cref="IzipayNotificationProcessor"/>).
/// </summary>
public interface IIzipaySessionService
{
    /// <summary>Reserva la correlación antes de solicitar el token de un solo uso.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="userId">Usuario del token (debe ser el propietario de la cuenta).</param>
    /// <param name="orderId">Orden de contratación.</param>
    /// <param name="request">Condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token efímero y la correlación; nunca se guarda el token.</returns>
    Task<ApiResponse<IzipayCheckoutSession>> PrepareAsync(int companyId, Guid userId, Guid orderId, IzipaySessionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento Izipay de una orden propia. No consulta al proveedor ni entrega el token.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="userId">Usuario del token (debe ser el propietario).</param>
    /// <param name="orderId">Orden de contratación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El estado del intento.</returns>
    Task<ApiResponse<IzipaySessionStatus>> GetAsync(int companyId, Guid userId, Guid orderId, CancellationToken cancellationToken = default);
}