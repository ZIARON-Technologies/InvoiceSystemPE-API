using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simula el precio de una mejora personalizada inmediata sin crear una orden.</summary>
public interface ICotizacionPropuestaInmediataService
{
    /// <summary>Calcula el crédito proporcional y el costo de la propuesta aceptada.</summary>
    Task<ApiResponse<CotizacionPropuestaInmediata>> ConsultarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default);
}