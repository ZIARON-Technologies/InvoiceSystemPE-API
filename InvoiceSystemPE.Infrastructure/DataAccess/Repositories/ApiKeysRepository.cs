using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Claves de integración limitadas explícitamente a una empresa.</summary>
public sealed class ApiKeysRepository(AppDbContext db) : IRepositorioApiKeys
{
    public Task<List<ApiKey>> ListarAsync(int empresaId, CancellationToken cancellationToken = default) =>
        db.ApiKeys.AsNoTracking().Where(k => k.EmpresaId == empresaId).OrderByDescending(k => k.CreadoEl).ToListAsync(cancellationToken);

    public Task<ApiKey> ObtenerAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default) =>
        db.ApiKeys.FirstOrDefaultAsync(k => k.EmpresaId == empresaId && k.IdPublico == idPublico, cancellationToken);

    public void Agregar(ApiKey apiKey) => db.ApiKeys.Add(apiKey);
    public void Auditar(Auditoria auditoria) => db.Auditorias.Add(auditoria);
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}