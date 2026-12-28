using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Monitoreo;

/// <summary>Informa la disponibilidad de la aplicación.</summary>
public interface IEstadoServicioService
{
    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    ApiResponse<EstadoServicio> Obtener();
}