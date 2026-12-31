using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Auditoría en memoria.</summary>
internal sealed class InMemoryAudit : IAuditLog
{
    /// <summary>Registros guardados.</summary>
    public List<AuditLog> Records { get; } = [];

    /// <summary>Guarda el registro de inmediato.</summary>
    /// <param name="audit">Registro a guardar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardarlo.</returns>
    public Task RegisterAsync(AuditLog audit, CancellationToken cancellationToken = default)
    {
        Records.Add(audit);
        return Task.CompletedTask;
    }

    /// <summary>Últimos eventos de seguridad de un usuario (los que lo tienen como protagonista).</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="prefix">Prefijo de las acciones a listar.</param>
    /// <param name="top">Cantidad máxima.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los eventos, del más reciente al más antiguo.</returns>
    public Task<IReadOnlyList<AuditLog>> RecentAsync(int userId, string prefix, int top, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<AuditLog>>([.. Records.Where(a => a.UserId == userId && a.Action.StartsWith(prefix, StringComparison.Ordinal))
            .OrderByDescending(a => a.Date).Take(top)]);
    }

    /// <summary>Indica si ya hay un registro de la acción para la empresa desde una fecha (evita avisos repetidos).</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="action">Acción.</param>
    /// <param name="from">Desde cuándo (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si existe.</returns>
    public Task<bool> ExistsAsync(int companyId, string action, DateTime from, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Records.Exists(a => a.CompanyId == companyId && a.Action == action && a.Date >= from));
    }
}