using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Comprueba una tarjeta de prueba con el proveedor antes de asociarla a una cuenta.</summary>
public interface IConciliacionTarjetasService
{
    /// <summary>Consulta una eliminación pendiente sin deducir la eliminación de una tarjeta inactiva o no encontrada.</summary>
    Task<ApiResponse<EstadoEliminacionTarjeta>> ConsultarEliminacionAsync(Guid operadorId, Guid tarjetaId, string motivo, CancellationToken cancellationToken = default);

    /// <summary>Consulta la tarjeta y solo concilia cuando pertenece al cliente cifrado original.</summary>
    Task<ApiResponse<bool>> ConciliarRegistroAsync(Guid operadorId, Guid tarjetaId, SolicitudConciliacionTarjeta solicitud, CancellationToken cancellationToken = default);
}