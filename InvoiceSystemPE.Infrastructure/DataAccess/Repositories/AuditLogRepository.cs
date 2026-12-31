using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Guarda la auditoría con el mismo contexto de la operación: si se llama dentro de una transacción de negocio, el
/// registro se confirma o se deshace junto con ella. Completa lo que falte desde la solicitud actual (IP, seguimiento,
/// usuario del token y fecha) sin confiar en datos enviados por el cliente.
/// </summary>
public sealed class AuditLogRepository(AppDbContext db, ICurrentClient client, TimeProvider clock) : IAuditLog
{
    /// <summary>Guarda el registro de inmediato.</summary>
    /// <param name="audit">Registro a guardar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardarlo.</returns>
    public async Task RegisterAsync(AuditLog audit, CancellationToken cancellationToken = default)
    {
        audit.Ip ??= client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip;
        audit.Correlation ??= client.Correlation is { Length: > 64 } correlation ? correlation[..64] : client.Correlation;
        audit.Result ??= AuditResults.Success;
        if (audit.Date == default)
        {
            audit.Date = clock.GetUtcNow().UtcDateTime;
        }

        if (audit.UserId is null && client.UserPublicId is { } userPublicId)
        {
            audit.UserId = await db.Users.AsNoTracking()
                .Where(u => u.PublicId == userPublicId)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Últimos eventos de seguridad de un usuario (los que lo tienen como protagonista).</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="prefix">Prefijo de las acciones a listar.</param>
    /// <param name="top">Cantidad máxima.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los eventos, del más reciente al más antiguo.</returns>
    public async Task<IReadOnlyList<AuditLog>> RecentAsync(int userId, string prefix, int top, CancellationToken cancellationToken = default)
    {
        return await db.Audits.AsNoTracking()
            .Where(a => a.UserId == userId && a.Action.StartsWith(prefix))
            .OrderByDescending(a => a.Date)
            .ThenByDescending(a => a.Id)
            .Take(top)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Indica si ya hay un registro de la acción para la empresa desde una fecha (evita avisos repetidos).</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="action">Acción.</param>
    /// <param name="from">Desde cuándo (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si existe.</returns>
    public Task<bool> ExistsAsync(int companyId, string action, DateTime from, CancellationToken cancellationToken = default)
    {
        return db.Audits.AnyAsync(a => a.CompanyId == companyId && a.Action == action && a.Date >= from, cancellationToken);
    }
}