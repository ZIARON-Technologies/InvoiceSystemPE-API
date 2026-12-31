using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta el precio referencial de un plan para la cuenta de la empresa activa.</summary>
public interface ICotizacionPlanesService
{
    /// <summary>Calcula una vista informativa sin modificar suscripciones ni generar pagos.</summary>
    /// <param name="empresaId">Empresa activa asociada a la cuenta.</param>
    /// <param name="usuarioIdPublico">Propietario que solicita la consulta.</param>
    /// <param name="solicitud">Plan y ciclo elegido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Precio referencial o motivo por el que no se puede calcular.</returns>
    Task<ApiResponse<CotizacionPlan>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionPlan solicitud, CancellationToken cancellationToken = default);
}