using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra o revoca condiciones de renovación sin ejecutar cobros automáticos.</summary>
public interface IRenovacionAutorizacionService
{
    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    Task<ApiResponse<CondicionesRenovacionPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Consulta las condiciones actualmente aceptadas por el titular.</summary>
    Task<ApiResponse<AutorizacionRenovacionDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Guarda condiciones expresas, sin efectuar ni programar un cobro.</summary>
    Task<ApiResponse<AutorizacionRenovacionDetalle>> AutorizarAsync(int empresaId, Guid usuarioId, SolicitudAutorizacionRenovacion solicitud, CancellationToken cancellationToken = default);

    /// <summary>Revoca las condiciones para nuevos cobros y conserva el historial.</summary>
    Task<ApiResponse<ResultadoRevocacionRenovacion>> RevocarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);
}