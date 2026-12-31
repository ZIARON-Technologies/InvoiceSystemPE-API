using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula una simulación del cambio de un período pagado.</summary>
public interface ICotizacionCambioService
{
    /// <summary>Obtiene una cotización informativa para el propietario de la cuenta.</summary>
    Task<ApiResponse<CotizacionCambio>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken = default);
}