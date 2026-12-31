using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta administrativa auditada de solicitudes comerciales.</summary>
public interface IPlatformCustomPlanRequestService
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas y conserva el motivo para el titular.</summary>
    Task<ApiResponse<bool>> CloseAsync(Guid operatorId, Guid requestId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes para un operador activo con MFA.</summary>
    Task<ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>> ListAsync(Guid operatorId, long beforeOf, int limit, CancellationToken cancellationToken = default);
}