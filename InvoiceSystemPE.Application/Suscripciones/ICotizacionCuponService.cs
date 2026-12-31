using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simula descuentos sin comprometer la disponibilidad del cupón.</summary>
public interface ICotizacionCuponService
{
    /// <summary>Calcula el precio referencial de un primer período con cupón elegible.</summary>
    Task<ApiResponse<CotizacionCupon>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionCupon solicitud, CancellationToken cancellationToken = default);
}