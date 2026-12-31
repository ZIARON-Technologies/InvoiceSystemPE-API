using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Implementación de <see cref="ICompanyRepository"/> con Entity Framework Core.
/// </summary>
public sealed class CompanyRepository(AppDbContext db) : ICompanyRepository
{
    /// <summary>Comprueba que la cuenta y su titular permanezcan activos.</summary>
    public Task<bool> ActiveOwnAccountAsync(int accountId, int userId, CancellationToken cancellationToken = default)
    {
        return db.Accounts.AsNoTracking().AnyAsync(c => c.Id == accountId && c.Active && c.Users.Any(u => u.UserId == userId && u.IsOwner && u.User.Active), cancellationToken);
    }

    /// <summary>Desactiva una empresa de su propietario y revoca sus integraciones en una operación auditada.</summary>
    public async Task<bool> DeactivateWithAuditAsync(int companyId, Guid ownerId, DateTime now, CancellationToken cancellationToken = default)
    {
        var accountId = await db.Companies.Where(x => x.Id == companyId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        return await RunWithAccountLockAsync(accountId.Value, async () =>
        {
            var company = await db.Companies.SingleOrDefaultAsync(x => x.Id == companyId && x.AccountId == accountId.Value && x.Active && x.Account.Active, cancellationToken);
            var owner = await db.UserAccounts.Include(x => x.User).SingleOrDefaultAsync(x => x.AccountId == accountId.Value && x.IsOwner && x.User.PublicId == ownerId && x.User.Active, cancellationToken);
            if (company is null || owner is null)
            {
                return false;
            }

            var passwords = await db.ApiKeys.Where(x => x.CompanyId == companyId && !x.Revoked).ToListAsync(cancellationToken);
            foreach (var password in passwords)
            {
                password.Revoked = true;
            }

            company.Active = false;
            db.Audits.Add(new AuditLog { AccountId = accountId.Value, CompanyId = company.Id, UserId = owner.UserId, Action = AuditActions.DeactivatedCompany, Entity = nameof(Company), EntityId = company.PublicId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { RevokedIntegrations = passwords.Count }), Date = now });
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);
    }

    /// <summary>Serializa por cuenta la validación y el registro de una empresa.</summary>
    public async Task<T> RunWithAccountLockAsync<T>(int accountId, Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message034);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            var exists = await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").AsNoTracking().AnyAsync(cancellationToken);
            if (!exists)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message030);
            }
        }

        var result = await operation();
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }


    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Account> GetOwnAccountAsync(int userId, CancellationToken cancellationToken = default)
    {
        return db.Accounts.Include(c => c.Roles)
            .Where(c => c.Users.Any(u => u.UserId == userId && u.IsOwner))
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsRucInAccountAsync(int accountId, string ruc, CancellationToken cancellationToken = default)
    {
        return db.Companies.AnyAsync(e => e.AccountId == accountId && e.Ruc == ruc, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="access">Valor de entrada 'access'.</param>
    public void Add(Company company, CompanyUser access)
    {
        db.Companies.Add(company);
        access.Company = company;
        db.UserCompanies.Add(access);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="account">Valor de entrada 'account'.</param>
    /// <param name="owner">Valor de entrada 'owner'.</param>
    public void AddAccount(Account account, AccountUser owner)
    {
        owner.Account = account;
        db.UserAccounts.Add(owner);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Company> GetAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.Companies.FirstOrDefaultAsync(e => e.Id == companyId, cancellationToken);
    }

    /// <summary>Obtiene el acceso vigente del usuario a una empresa.</summary>
    public Task<CompanyUser> GetAccessAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters().Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.VoidedAt == null && x.User.PublicId == userPublicId, cancellationToken);
    }

    /// <summary>Indica si el usuario es propietario de la cuenta dueña de la empresa.</summary>
    public Task<bool> IsOwnerAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        return db.Companies.AnyAsync(x => x.Id == companyId && x.Active && x.Account.Active
            && x.Account.Users.Any(u => u.IsOwner && u.User.Active && u.User.PublicId == userPublicId), cancellationToken);
    }

    /// <summary>Cuenta administradores activos para proteger el último acceso de la empresa.</summary>
    public Task<int> CountActiveAdminsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters().CountAsync(x => x.CompanyId == companyId && x.VoidedAt == null && x.Active && x.User.Active && x.Role.IsAdmin, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}