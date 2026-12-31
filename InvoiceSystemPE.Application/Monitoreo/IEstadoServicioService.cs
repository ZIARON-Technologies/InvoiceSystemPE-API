using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Monitoreo;

/// <summary>Informa la disponibilidad de la aplicación y si sus dependencias responden.</summary>
public interface IEstadoServicioService
{
    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    /// <returns>El estado de la aplicación.</returns>
    ApiResponse<EstadoServicio> Obtener();

    /// <summary>Comprueba las dependencias; responde 503 si alguna no responde.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de preparación con el detalle de cada dependencia.</returns>
    Task<ApiResponse<EstadoPreparacion>> ObtenerPreparacionAsync(CancellationToken cancellationToken = default);

    /// <summary>Estado de los servicios externos; informativo, siempre responde 200.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    Task<ApiResponse<ServiciosExternosVerificados>> ObtenerServiciosExternosAsync(CancellationToken cancellationToken = default);
}