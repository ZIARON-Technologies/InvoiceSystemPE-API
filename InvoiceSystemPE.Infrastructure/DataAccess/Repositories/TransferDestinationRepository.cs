using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste destinos de transferencia y auditorías de plataforma.</summary>
public sealed class TransferDestinationRepository(AppDbContext db, ICurrentClient client) : ITransferDestinationRepository
{
    /// <summary>Lista los destinos, con opción de incluir los desactivados.</summary>
    public async Task<IReadOnlyList<TransferDestination>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        return await db.Set<TransferDestination>().AsNoTracking().Include(x => x.FinancialInstitution).Where(x => includeInactive || x.Active && x.FinancialInstitution.Active).OrderBy(x => x.Entity).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Registra un destino con su auditoría.</summary>
    public async Task<bool> CreateAsync(TransferDestination destination, AuditLog audit, CancellationToken cancellationToken = default)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var entityName = await db.Set<FinancialInstitution>().AsNoTracking().Where(x => x.Id == destination.FinancialInstitutionId && x.Active).Select(x => x.Name).SingleOrDefaultAsync(cancellationToken);
        if (entityName is null)
        {
            return false;
        }

        destination.Entity = entityName;
        audit.Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip;
        db.Add(destination);
        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Desactiva un destino y registra la auditoría sin eliminar su historial.</summary>
    public async Task<bool> DeactivateAsync(Guid destinationId, AuditLog audit, CancellationToken cancellationToken = default)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var query = db.Database.IsSqlServer()
            ? db.Set<TransferDestination>().FromSql($"SELECT * FROM [Platform].[TransferDestination] WITH (UPDLOCK, HOLDLOCK) WHERE [PublicId] = {destinationId}")
            : db.Set<TransferDestination>().AsQueryable();
        var destination = await query.SingleOrDefaultAsync(x => x.PublicId == destinationId && x.Active, cancellationToken);
        if (destination is null)
        {
            return false;
        }

        destination.Active = false;
        audit.Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip;
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        return true;
    }

    private Task<bool> AuthorizedAsync(AuditLog audit, CancellationToken cancellationToken)
    {
        return db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == audit.UserId && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
    }
}