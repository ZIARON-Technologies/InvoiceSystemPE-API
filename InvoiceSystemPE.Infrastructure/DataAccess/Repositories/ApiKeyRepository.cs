using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Claves de integración limitadas explícitamente a una empresa.
/// </summary>
public sealed class ApiKeyRepository(AppDbContext db) : IApiKeyRepository
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<ApiKey>> ListAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.ApiKeys.AsNoTracking().Where(k => k.CompanyId == companyId).OrderByDescending(k => k.CreatedAt).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiKey> GetAsync(int companyId, Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.ApiKeys.FirstOrDefaultAsync(k => k.CompanyId == companyId && k.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="apiKey">Valor de entrada 'apiKey'.</param>
    public void Add(ApiKey apiKey)
    {
        db.ApiKeys.Add(apiKey);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="audit">Valor de entrada 'audit'.</param>
    public void Audit(AuditLog audit)
    {
        db.Audits.Add(audit);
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