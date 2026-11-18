using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Claves de integración limitadas explícitamente a una empresa.
/// </summary>
public sealed class ApiKeysRepository(AppDbContext db) : IRepositorioApiKeys
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<ApiKey>> ListarAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.ApiKeys.AsNoTracking().Where(k => k.EmpresaId == empresaId).OrderByDescending(k => k.CreadoEl).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiKey> ObtenerAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.ApiKeys.FirstOrDefaultAsync(k => k.EmpresaId == empresaId && k.IdPublico == idPublico, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="apiKey">Valor de entrada 'apiKey'.</param>
    public void Agregar(ApiKey apiKey)
    {
        db.ApiKeys.Add(apiKey);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="auditoria">Valor de entrada 'auditoria'.</param>
    public void Auditar(Auditoria auditoria)
    {
        db.Auditorias.Add(auditoria);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}