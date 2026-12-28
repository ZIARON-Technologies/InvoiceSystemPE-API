using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra y consulta las necesidades comerciales del titular de una cuenta.</summary>
public interface ISolicitudesPlanPersonalizadoService
{
    /// <summary>Registra una solicitud idempotente sin contratar ni cobrar.</summary>
    Task<ApiResponse<SolicitudPlanPersonalizadoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudPlanPersonalizadoEntrada entrada, CancellationToken cancellationToken = default);

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    Task<ApiResponse<bool>> RetirarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default);

    /// <summary>Consulta solicitudes de la cuenta por cursor.</summary>
    Task<ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, long antesDe, int limite, CancellationToken cancellationToken = default);
}