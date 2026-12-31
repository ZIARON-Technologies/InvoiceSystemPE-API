using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula la renovación autorizada de forma informativa sin reservar ni cobrar.</summary>
public interface IRenovacionProyeccionService
{
    /// <summary>Proyecta el siguiente período y contrasta el importe con el límite aceptado.</summary>
    Task<ApiResponse<ProyeccionRenovacion>> ConsultarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);
}