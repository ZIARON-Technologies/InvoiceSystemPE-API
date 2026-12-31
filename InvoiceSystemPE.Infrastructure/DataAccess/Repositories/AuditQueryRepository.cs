using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Traceability;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Consultas administrativas de auditoría y eventos técnicos. Sin conteo total: se pide un registro más para saber si
/// hay otra página. El rango de fechas es obligatorio para no recorrer toda la tabla.
/// </summary>
public sealed class AuditQueryRepository(AppDbContext db) : IAuditQueryRepository
{
    /// <summary>Registros de auditoría, del más reciente al más antiguo.</summary>
    /// <param name="filter">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    public async Task<PageQuery<AuditLogEntry>> ListAuditAsync(AuditFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Audits.AsNoTracking().Where(a => a.Date >= filter.From && a.Date < filter.Until);
        if (filter.AccountId is { } accountId)
        {
            query = query.Where(a => a.AccountId == accountId);
        }

        if (filter.CompanyId is { } companyId)
        {
            query = query.Where(a => a.CompanyId == companyId);
        }

        if (filter.UserId is { } userId)
        {
            query = query.Where(a => a.UserId == userId);
        }

        if (!string.IsNullOrEmpty(filter.PrefixAction))
        {
            query = query.Where(a => a.Action.StartsWith(filter.PrefixAction));
        }

        if (!string.IsNullOrEmpty(filter.Result))
        {
            query = query.Where(a => a.Result == filter.Result);
        }

        if (!string.IsNullOrEmpty(filter.Correlation))
        {
            query = query.Where(a => a.Correlation == filter.Correlation);
        }

        // Con cuenta, empresa o usuario, los índices (…, Fecha) dan el orden. Sin ellos no hay índice por fecha: se ordena
        // por la clave (creciente al insertar, casi igual al orden por fecha) para recorrer la tabla hacia atrás y
        // detenerse al llenar la página, en lugar de ordenar el rango completo. No se agregó un índice por Fecha para no
        // encarecer cada inserción sin medición real.
        var sorted = filter.AccountId is null && filter.CompanyId is null && filter.UserId is null
            ? query.OrderByDescending(a => a.Id)
            : query.OrderByDescending(a => a.Date).ThenByDescending(a => a.Id);
        var rows = await sorted
            .Skip((filter.PageNumber - 1) * filter.Size)
            .Take(filter.Size + 1)
            .Select(a => new AuditLogEntry(
                a.Date,
                a.Action,
                a.Result,
                a.Entity,
                a.EntityId,
                a.Detail,
                a.Ip,
                a.Correlation,
                db.Users.Where(u => u.Id == a.UserId).Select(u => (Guid?)u.PublicId).FirstOrDefault(),
                db.Users.Where(u => u.Id == a.UserId).Select(u => u.Email).FirstOrDefault(),
                db.Companies.IgnoreQueryFilters().Where(e => e.Id == a.CompanyId).Select(e => (Guid?)e.PublicId).FirstOrDefault(),
                db.Companies.IgnoreQueryFilters().Where(e => e.Id == a.CompanyId).Select(e => e.Ruc).FirstOrDefault(),
                db.Accounts.Where(c => c.Id == a.AccountId).Select(c => (Guid?)c.PublicId).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PageQuery<AuditLogEntry>([.. rows.Take(filter.Size)], filter.PageNumber, filter.Size, rows.Count > filter.Size);
    }

    /// <summary>Eventos técnicos, del más reciente al más antiguo.</summary>
    /// <param name="filter">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    public async Task<PageQuery<TechnicalEvent>> ListEventsAsync(TechnicalEventFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Set<TechnicalEvent>().AsNoTracking().Where(e => e.Date >= filter.From && e.Date < filter.Until);
        if (!string.IsNullOrEmpty(filter.Source))
        {
            query = query.Where(e => e.Source == filter.Source);
        }

        if (!string.IsNullOrEmpty(filter.Type))
        {
            query = query.Where(e => e.Type == filter.Type);
        }

        if (!string.IsNullOrEmpty(filter.Correlation))
        {
            query = query.Where(e => e.Correlation == filter.Correlation);
        }

        var rows = await query
            .OrderByDescending(e => e.Id)
            .Skip((filter.PageNumber - 1) * filter.Size)
            .Take(filter.Size + 1)
            .ToListAsync(cancellationToken);

        return new PageQuery<TechnicalEvent>([.. rows.Take(filter.Size)], filter.PageNumber, filter.Size, rows.Count > filter.Size);
    }

    /// <summary>Identificador interno de una cuenta por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    public Task<int?> AccountIdAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Accounts.AsNoTracking().Where(c => c.PublicId == publicId).Select(c => (int?)c.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Identificador interno de una empresa por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    public Task<int?> CompanyIdAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Companies.IgnoreQueryFilters().AsNoTracking().Where(e => e.PublicId == publicId).Select(e => (int?)e.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Identificador interno de un usuario por su identificador público.</summary>
    /// <param name="publicId">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    public Task<int?> UserIdAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Users.AsNoTracking().Where(u => u.PublicId == publicId).Select(u => (int?)u.Id).FirstOrDefaultAsync(cancellationToken);
    }
}