using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>
/// Prepara sesiones de prueba de Izipay para órdenes iniciales, con cupón, cambios de plan aceptados y propuestas
/// personalizadas, con las mismas comprobaciones del checkout. No acredita pagos: eso solo ocurre al procesar una
/// notificación firmada (<see cref="ProcesadorNotificacionesIzipay"/>).
/// </summary>
public interface ISesionIzipayService
{
    /// <summary>Reserva la correlación antes de solicitar el token de un solo uso.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioId">Usuario del token (debe ser el propietario de la cuenta).</param>
    /// <param name="ordenId">Orden de contratación.</param>
    /// <param name="solicitud">Condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token efímero y la correlación; nunca se guarda el token.</returns>
    Task<ApiResponse<SesionCheckoutIzipay>> PrepararAsync(int empresaId, Guid usuarioId, Guid ordenId, SolicitudSesionIzipay solicitud, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento Izipay de una orden propia. No consulta al proveedor ni entrega el token.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioId">Usuario del token (debe ser el propietario).</param>
    /// <param name="ordenId">Orden de contratación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El estado del intento.</returns>
    Task<ApiResponse<EstadoSesionIzipay>> ObtenerAsync(int empresaId, Guid usuarioId, Guid ordenId, CancellationToken cancellationToken = default);
}