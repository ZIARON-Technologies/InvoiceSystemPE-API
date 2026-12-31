using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Traceability;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consultas administrativas de solo lectura sobre la auditoría y los eventos técnicos (sin el filtro por empresa activa).</summary>
public interface IAuditQueryRepository
{
    /// <summary>Registros de auditoría, del más reciente al más antiguo.</summary>
    /// <param name="filter">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<PageQuery<AuditLogEntry>> ListAuditAsync(AuditFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Eventos técnicos, del más reciente al más antiguo.</summary>
    /// <param name="filter">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<PageQuery<TechnicalEvent>> ListEventsAsync(TechnicalEventFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de una cuenta por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> AccountIdAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de una empresa por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> CompanyIdAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de un usuario por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> UserIdAsync(Guid publicId, CancellationToken cancellationToken = default);
}