using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class CredencialesEmpresaRepository(AppDbContext db) : IRepositorioCredencialesEmpresa { public Task<EmpresaCredencial> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default) => db.EmpresasCredenciales.FirstOrDefaultAsync(x => x.EmpresaId == empresaId, cancellationToken); public void Agregar(EmpresaCredencial credencial) => db.EmpresasCredenciales.Add(credencial); public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken); }