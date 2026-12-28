using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta administrativa auditada de solicitudes comerciales.</summary>
public interface ISolicitudesPlanPersonalizadoPlataformaService
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas y conserva el motivo para el titular.</summary>
    Task<ApiResponse<bool>> CerrarAsync(Guid operadorId, Guid solicitudId, string motivo, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes para un operador activo con MFA.</summary>
    Task<ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>> ListarAsync(Guid operadorId, long antesDe, int limite, CancellationToken cancellationToken = default);
}