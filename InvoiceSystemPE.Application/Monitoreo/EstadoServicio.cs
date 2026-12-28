using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Application.Monitoreo;

/// <summary>Estado de disponibilidad y hora UTC.</summary>
public sealed record EstadoServicio(string Status, DateTime TimestampUtc);

/// <summary>Informa la disponibilidad de la aplicación.</summary>
public sealed class EstadoServicioService(TimeProvider reloj) : IEstadoServicioService
{
    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    public ApiResponse<EstadoServicio> Obtener()
    {
        return ApiResponse<EstadoServicio>.Ok(new EstadoServicio("OK", reloj.GetUtcNow().UtcDateTime), AppResponseMessages.EndpointOperations.HealthGet, AppResponseCodes.Messages.EndpointOperations.HealthGet);
    }
}