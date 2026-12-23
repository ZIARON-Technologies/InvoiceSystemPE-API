using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Prepara y consulta un checkout de prueba sin activar la suscripción.</summary>
public interface ICheckoutService
{
    /// <summary>Reserva un intento por orden y prepara el checkout con el proveedor.</summary>
    Task<ApiResponse<CheckoutDetalle>> PrepararAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCheckout solicitud, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento ya reservado para una orden de la cuenta.</summary>
    Task<ApiResponse<CheckoutDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Consulta directamente al proveedor y aplica el pago si la transición desde prueba es válida.</summary>
    Task<ApiResponse<VerificacionPagoDetalle>> VerificarPagoAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Consulta al proveedor una referencia de pago ambigua antes de vincularla.</summary>
    Task<ApiResponse<VerificacionPagoDetalle>> ConciliarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudConciliacionPago solicitud, CancellationToken cancellationToken = default);

    /// <summary>Procesa internamente una referencia obtenida de un evento consultado a la pasarela.</summary>
    Task<ApiResponse<VerificacionPagoDetalle>> VerificarReferenciaProveedorAsync(string referencia, CancellationToken cancellationToken = default);

    /// <summary>Reconcilia internamente una orden consultada al proveedor, sin crear otra orden.</summary>
    Task<ApiResponse<bool>> ProcesarOrdenConsultadaAsync(OrdenPasarela ordenProveedor, CancellationToken cancellationToken = default);
}