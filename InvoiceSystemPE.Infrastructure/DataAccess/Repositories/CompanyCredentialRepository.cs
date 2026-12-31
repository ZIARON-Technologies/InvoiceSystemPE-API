using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Implementación de <see cref="ICompanyCredentialRepository"/> con Entity Framework Core.
/// </summary>
public sealed class CompanyCredentialRepository(AppDbContext db) : ICompanyCredentialRepository
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyCredential> GetAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.CredentialCompanies.FirstOrDefaultAsync(x => x.CompanyId == companyId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="credential">Valor de entrada 'credential'.</param>
    public void Add(CompanyCredential credential)
    {
        db.CredentialCompanies.Add(credential);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ActiveCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.Companies.AnyAsync(x => x.Id == companyId && x.Active && x.Account.Active, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> SaveActiveCompanyIfAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var accountId = await db.Companies.Where(x => x.Id == companyId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        return await new CompanyRepository(db).RunWithAccountLockAsync(accountId.Value, async () =>
        {
            if (!await ActiveCompanyAsync(companyId, cancellationToken))
            {
                return false;
            }

            await db.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);
    }
}