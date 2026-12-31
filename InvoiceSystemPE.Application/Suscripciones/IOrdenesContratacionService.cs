using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Gestiona solicitudes comerciales sin procesar pagos ni activar planes.</summary>
public interface IOrdenesContratacionService
{
    /// <summary>Registra una intención de cambio de plan sin iniciar pagos.</summary>
    Task<ApiResponse<OrdenContratacionDetalle>> CrearCambioAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCambio solicitud, CancellationToken cancellationToken = default);

    /// <summary>Reserva un cupón y crea una orden sin iniciar el cobro.</summary>
    Task<ApiResponse<OrdenCuponDetalle>> CrearConCuponAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCupon solicitud, CancellationToken cancellationToken = default);

    /// <summary>Libera una reserva sin intento de pago ni voucher pendiente o aprobado.</summary>
    Task<ApiResponse<bool>> LiberarCuponAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Registra la aceptación de las condiciones de cambio vigentes, sin cobrar.</summary>
    Task<ApiResponse<bool>> AceptarCambioAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAceptacionCambio solicitud, CancellationToken cancellationToken = default);

    /// <summary>Aplica un cambio aceptado de importe cero sin crear un pago.</summary>
    Task<ApiResponse<bool>> AplicarCambioSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Confirma y aplica un cupón que cubre el importe completo de la orden.</summary>
    Task<ApiResponse<bool>> AplicarCuponSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, bool aceptaCondiciones, CondicionesCheckout condiciones, CancellationToken cancellationToken = default);

    /// <summary>Crea o recupera una solicitud, siempre limitada a la cuenta del propietario.</summary>
    Task<ApiResponse<OrdenContratacionDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenContratacion solicitud, CancellationToken cancellationToken = default);

    /// <summary>Lista las órdenes de la cuenta del propietario con sus estados de pago.</summary>
    Task<ApiResponse<Pagina<OrdenContratacionResumen>>> ListarAsync(int empresaId, Guid usuarioIdPublico, int numeroPagina, int tamano, CancellationToken cancellationToken = default);
}