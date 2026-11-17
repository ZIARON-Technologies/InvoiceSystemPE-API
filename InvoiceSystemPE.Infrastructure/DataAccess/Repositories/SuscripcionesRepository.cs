using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class SuscripcionesRepository(AppDbContext db) : IRepositorioSuscripciones
{
    public Task<Suscripcion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default) =>
        db.Suscripciones.Include(s => s.Plan).Where(s => s.CuentaId == cuentaId).OrderByDescending(s => s.FechaInicio).FirstOrDefaultAsync(cancellationToken);

    public async Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, CancellationToken cancellationToken = default)
    {
        var empresas = await db.Empresas.CountAsync(e => e.CuentaId == cuentaId, cancellationToken);
        var usuarios = await db.CuentasUsuarios.CountAsync(u => u.CuentaId == cuentaId, cancellationToken);
        var comprobantes = await db.Comprobantes.IgnoreQueryFilters().CountAsync(c => c.Empresa.CuentaId == cuentaId && c.FechaEmision >= desdeUtc, cancellationToken);
        return (empresas, usuarios, comprobantes);
    }
}