using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persistencia del catálogo financiero y su auditoría.</summary>
public sealed class FinancialInstitutionRepository(AppDbContext db, ICurrentClient client) : IFinancialInstitutionRepository
{
    /// <summary>Busca una entidad activa por código estable.</summary>
    public Task<FinancialInstitution> GetActiveAsync(string code, CancellationToken cancellationToken = default)
    {
        return db.Set<FinancialInstitution>().AsNoTracking().FirstOrDefaultAsync(x => x.Code == code && x.Active, cancellationToken);
    }

    /// <summary>Busca una entidad por su código estable, incluso si fue desactivada.</summary>
    public Task<FinancialInstitution> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return db.Set<FinancialInstitution>().AsNoTracking().FirstOrDefaultAsync(x => x.Code == code, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<FinancialInstitution>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.Set<FinancialInstitution>().AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Agrega una entidad y registra la acción en una sola operación.</summary>
    public async Task<bool> CreateAsync(FinancialInstitution entity, AuditLog audit, CancellationToken cancellationToken = default)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        db.Set<FinancialInstitution>().Add(entity);
        audit.Detail = System.Text.Json.JsonSerializer.Serialize(new { entity.Code, entity.Name, entity.Active });
        audit.Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip;
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }

    /// <summary>Cambia el nombre o la disponibilidad sin modificar el código estable.</summary>
    public async Task<bool> UpdateAsync(Guid publicId, string name, bool active, AuditLog audit, CancellationToken cancellationToken = default)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var query = db.Database.IsSqlServer()
            ? db.Set<FinancialInstitution>().FromSql($"SELECT * FROM [Platform].[FinancialInstitution] WITH (UPDLOCK, HOLDLOCK) WHERE [PublicId] = {publicId}")
            : db.Set<FinancialInstitution>().AsQueryable();
        var entity = await query.SingleOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        audit.Detail = System.Text.Json.JsonSerializer.Serialize(new { entity.Code, PreviousName = entity.Name, PreviousActive = entity.Active, NewName = name, NewActive = active });
        entity.Name = name;
        entity.Active = active;
        audit.Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip;
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }
    private Task<bool> AuthorizedAsync(AuditLog audit, CancellationToken cancellationToken)
    {
        return db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == audit.UserId && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
    }
}