using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class SuscripcionesRepository(AppDbContext db) : IRepositorioSuscripciones
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Plan>> ListarPlanesAsync(CancellationToken cancellationToken = default)
    {
        return await db.Planes.AsNoTracking().Include(p => p.Beneficios).Where(p => p.Activo).OrderBy(p => p.Orden).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Suscripcion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return db.Suscripciones.Include(s => s.Plan).Where(s => s.CuentaId == cuentaId).OrderByDescending(s => s.FechaInicio).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="desdeUtc">Valor de entrada 'desdeUtc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, CancellationToken cancellationToken = default)
    {
        var empresas = await db.Empresas.CountAsync(e => e.CuentaId == cuentaId, cancellationToken);
        var usuariosDeCuenta = db.CuentasUsuarios.Where(u => u.CuentaId == cuentaId).Select(u => u.UsuarioId);
        var usuariosConAcceso = db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.Empresa.CuentaId == cuentaId && a.BajaEl == null)
            .Select(a => a.UsuarioId);
        var usuarios = await usuariosDeCuenta.Concat(usuariosConAcceso).Distinct().CountAsync(cancellationToken);
        var comprobantes = await db.Comprobantes.IgnoreQueryFilters().CountAsync(c => c.Empresa.CuentaId == cuentaId && c.FechaEmision >= desdeUtc, cancellationToken);

        return (empresas, usuarios, comprobantes);
    }

    /// <inheritdoc />
    public async Task<bool> UsuarioUsaCupoAsync(int cuentaId, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (await db.CuentasUsuarios.AnyAsync(u => u.CuentaId == cuentaId && u.UsuarioId == usuarioId, cancellationToken))
        {
            return true;
        }

        return await db.EmpresasUsuarios.IgnoreQueryFilters()
            .AnyAsync(a => a.Empresa.CuentaId == cuentaId && a.UsuarioId == usuarioId && a.BajaEl == null, cancellationToken);
    }
}