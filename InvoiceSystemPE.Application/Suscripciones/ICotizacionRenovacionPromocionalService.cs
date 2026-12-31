using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula de forma informativa la cobertura promocional de una renovación del mismo plan.</summary>
public interface ICotizacionRenovacionPromocionalService
{
    /// <summary>Consulta una renovación sin reservar, cobrar ni modificar la suscripción.</summary>
    Task<ApiResponse<CotizacionRenovacionPromocional>> ConsultarAsync(int empresaId, Guid usuarioId, SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken = default);
}