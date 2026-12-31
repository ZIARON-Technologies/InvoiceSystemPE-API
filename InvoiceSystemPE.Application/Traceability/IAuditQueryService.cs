using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Traceability;

namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Consulta administrativa de la auditoría y de los eventos técnicos. Toda consulta queda auditada.</summary>
public interface IAuditQueryService
{
    /// <summary>Auditoría de toda la plataforma (personal con permiso de plataforma y MFA).</summary>
    /// <param name="query">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PageQuery<AuditLogEntry>>> ListPlatformAsync(AuditQuery query, CancellationToken cancellationToken = default);

    /// <summary>Auditoría de la empresa activa (administradores de la empresa); nunca ve otras empresas.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="query">Filtros (se ignoran cuenta y empresa).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PageQuery<AuditLogEntry>>> ListCompanyAsync(int companyId, AuditQuery query, CancellationToken cancellationToken = default);

    /// <summary>Eventos técnicos de la plataforma.</summary>
    /// <param name="query">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PageQuery<TechnicalEventDetail>>> ListEventsAsync(TechnicalEventQuery query, CancellationToken cancellationToken = default);
}