using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Monitoring;

/// <summary>Informa la disponibilidad de la aplicación y si sus dependencias responden.</summary>
public interface IHealthService
{
    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    /// <returns>El estado de la aplicación.</returns>
    ApiResponse<HealthStatus> Get();

    /// <summary>Comprueba las dependencias; responde 503 si alguna no responde.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de preparación con el detalle de cada dependencia.</returns>
    Task<ApiResponse<ReadinessStatus>> GetPreparationAsync(CancellationToken cancellationToken = default);

    /// <summary>Estado de los servicios externos; informativo, siempre responde 200.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    Task<ApiResponse<ExternalServicesCheck>> GetExternalServicesAsync(CancellationToken cancellationToken = default);
}