using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta de autorización de plataforma directamente en la base de datos.</summary>
public sealed class PlatformPermissionRepository(AppDbContext db, ICurrentClient client = null, TimeProvider clock = null) : IPlatformPermissionRepository
{
    /// <summary>Concede el primer permiso administrador solo si nunca se ha registrado uno.</summary>
    public async Task<bool> InitializeAsync(Guid userPublicId, string ticket, string operatorName, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message041);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        await BlockAssignmentsAsync(cancellationToken);
        if (await db.Set<PlatformUserPermission>().AnyAsync(x => x.Code == PlatformPermissions.PermissionsManage, cancellationToken))
        {
            return false;
        }

        var user = await db.Users.SingleOrDefaultAsync(x => x.PublicId == userPublicId && x.Active && x.MfaEnabled, cancellationToken);
        if (user is null)
        {
            return false;
        }

        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = user.Id, Code = PlatformPermissions.PermissionsManage });
        db.Audits.Add(new AuditLog { UserId = user.Id, Action = "platform.permissions.initialize", Entity = nameof(PlatformUserPermission), EntityId = user.PublicId.ToString(), Date = nowUtc, Detail = System.Text.Json.JsonSerializer.Serialize(new { ticket, operatorName }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Modifica un permiso y su auditoría en una sola transacción, sin permitir autoasignación.</summary>
    public async Task<bool> ChangeAsync(Guid actorId, Guid userPublicId, string code, bool active, DateTime? expiresAt, string reason, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (actorId == userPublicId || db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            return false;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        await BlockAssignmentsAsync(cancellationToken);
        var currentInstant = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var authorizedActor = await db.Set<PlatformUserPermission>().AnyAsync(x => x.User.PublicId == actorId && x.User.Active && x.User.MfaEnabled && x.Code == PlatformPermissions.PermissionsManage && x.Active && (x.ExpiresAt == null || x.ExpiresAt > currentInstant), cancellationToken);
        var actor = await db.Users.SingleOrDefaultAsync(x => x.PublicId == actorId && x.Active, cancellationToken);
        var recipient = await db.Users.SingleOrDefaultAsync(x => x.PublicId == userPublicId && (!active || x.Active && x.MfaEnabled), cancellationToken);
        if (!authorizedActor || actor is null || recipient is null || active && expiresAt is not null && expiresAt <= currentInstant)
        {
            return false;
        }

        var permission = await db.Set<PlatformUserPermission>().SingleOrDefaultAsync(x => x.UserId == recipient.Id && x.Code == code, cancellationToken);
        if (permission is null)
        {
            if (!active)
            {
                return false;
            }

            permission = new PlatformUserPermission { UserId = recipient.Id, Code = code };
            db.Set<PlatformUserPermission>().Add(permission);
        }

        var previous = new { permission.Active, permission.ExpiresAt };
        permission.Active = active;
        permission.ExpiresAt = active ? expiresAt : null;
        db.Audits.Add(new AuditLog { UserId = actor.Id, Action = active ? "platform.permissions.conceder" : "platform.permissions.revoke", Entity = nameof(PlatformUserPermission), EntityId = userPublicId.ToString(), Date = currentInstant, Ip = client?.Ip is { Length: > 45 } ip ? ip[..45] : client?.Ip, Detail = System.Text.Json.JsonSerializer.Serialize(new { code, previous, active, expiresAt, reason }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    private async Task BlockAssignmentsAsync(CancellationToken cancellationToken)
    {
        if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync("SELECT COUNT_BIG(*) FROM [Security].[PlatformUserPermission] WITH (TABLOCKX, HOLDLOCK)", cancellationToken);
        }
    }

    /// <summary>Lista capacidades vigentes para una persona activa con MFA habilitado.</summary>
    public async Task<IReadOnlyList<string>> ListCurrentAsync(Guid userPublicId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return await db.Set<PlatformUserPermission>().AsNoTracking()
            .Where(x => x.User.PublicId == userPublicId && x.User.Active && x.User.MfaEnabled && x.Active && (x.ExpiresAt == null || x.ExpiresAt > nowUtc))
            .Select(x => x.Code).OrderBy(x => x).ToListAsync(cancellationToken);
    }

    /// <summary>Busca a una persona por su correo exacto, con sus permisos vigentes, y deja constancia de la consulta.</summary>
    public async Task<PlatformPermissionUser> SearchByEmailAsync(Guid actorId, string email, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var actor = await db.Users.AsNoTracking().Where(x => x.PublicId == actorId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        db.Audits.Add(new AuditLog { UserId = actor, Action = "platform.permissions.search", Entity = nameof(AppUser), EntityId = user?.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (user is null)
        {
            return null;
        }

        var permissions = await CurrentAsync(db.Set<PlatformUserPermission>().Where(x => x.UserId == user.Id), nowUtc, cancellationToken);
        return Map(user, permissions);
    }

    /// <summary>Lista a las personas que tienen al menos un permiso de plataforma vigente.</summary>
    public async Task<IReadOnlyList<PlatformPermissionUser>> ListAssignedAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var permissions = await CurrentAsync(db.Set<PlatformUserPermission>(), nowUtc, cancellationToken);
        return [.. permissions.GroupBy(x => x.UserId)
            .Select(g => Map(g.First().User, g))
            .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Datos visibles de la persona y sus permisos vigentes.</summary>
    private static PlatformPermissionUser Map(AppUser user, IEnumerable<PlatformUserPermission> permissions)
    {
        return new PlatformPermissionUser(user.PublicId, $"{user.Names} {user.PaternalSurname}".Trim(), user.Email, user.Active, user.MfaEnabled,
            [.. permissions.Select(x => new AssignedPlatformPermission(x.Code, x.ExpiresAt))]);
    }

    /// <summary>Permisos activos y no vencidos, con su usuario, ordenados por código.</summary>
    private static Task<List<PlatformUserPermission>> CurrentAsync(IQueryable<PlatformUserPermission> query, DateTime nowUtc, CancellationToken cancellationToken)
    {
        return query.AsNoTracking().Include(x => x.User)
            .Where(x => x.Active && (x.ExpiresAt == null || x.ExpiresAt > nowUtc))
            .OrderBy(x => x.Code).ToListAsync(cancellationToken);
    }
}