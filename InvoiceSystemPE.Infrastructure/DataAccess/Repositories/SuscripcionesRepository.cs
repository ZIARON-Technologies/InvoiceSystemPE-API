using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class SuscripcionesRepository(AppDbContext db, TimeProvider reloj = null) : IRepositorioSuscripciones
{
    /// <inheritdoc />
    public async Task<bool> CreditoObservadoAsync(int cuentaId, long periodoId, CancellationToken cancellationToken = default)
    {
        var visitados = new HashSet<long>();
        while (periodoId > 0 && visitados.Add(periodoId))
        {
            var periodo = await db.Set<PeriodoContratado>().AsNoTracking().Where(p => p.CuentaId == cuentaId && p.Id == periodoId)
                .Select(p => new
                {
                    Devuelto = p.PagoVerificado != null && p.PagoVerificado.CentimosDevueltos > 0,
                    OrigenPago = p.PagoVerificado != null && p.PagoVerificado.IntentoPago.Orden.CambioAlFinalizar == false && p.PagoVerificado.IntentoPago.Orden.CreditoPropuesto > 0 ? p.PagoVerificado.IntentoPago.Orden.PeriodoOrigenId : null,
                    OrigenVoucher = p.VoucherTransferencia != null && p.VoucherTransferencia.Orden.CambioAlFinalizar == false && p.VoucherTransferencia.Orden.CreditoPropuesto > 0 ? p.VoucherTransferencia.Orden.PeriodoOrigenId : null,
                    OrigenGratis = p.OrdenCambioSinCobro != null && p.OrdenCambioSinCobro.CambioAlFinalizar == false && p.OrdenCambioSinCobro.CreditoPropuesto > 0 ? p.OrdenCambioSinCobro.PeriodoOrigenId : null
                }).SingleOrDefaultAsync(cancellationToken);
            if (periodo is null || periodo.Devuelto)
            {
                return true;
            }

            var origen = periodo.OrigenPago ?? periodo.OrigenVoucher ?? periodo.OrigenGratis;
            if (origen is null)
            {
                return false;
            }

            periodoId = origen.Value;
        }

        return true;
    }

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
        var ahora = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        return db.Suscripciones.AsNoTracking().Include(s => s.Plan).Include(s => s.PeriodoContratado).ThenInclude(p => p.PropuestaPersonalizada).ThenInclude(p => p.Solicitud).Where(s => s.CuentaId == cuentaId && s.FechaInicio <= ahora).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="desdeUtc">Valor de entrada 'desdeUtc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, DateTime hastaUtc, CancellationToken cancellationToken = default)
    {
        var empresas = await db.Empresas.CountAsync(e => e.CuentaId == cuentaId && e.Activo, cancellationToken);
        var usuariosDeCuenta = db.CuentasUsuarios.Where(u => u.CuentaId == cuentaId).Select(u => u.UsuarioId);
        var usuariosConAcceso = db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.Empresa.CuentaId == cuentaId && a.Empresa.Activo && a.BajaEl == null)
            .Select(a => a.UsuarioId);
        var usuarios = await usuariosDeCuenta.Concat(usuariosConAcceso).Distinct().CountAsync(cancellationToken);
        var comprobantes = await db.Comprobantes.IgnoreQueryFilters().CountAsync(c => c.Empresa.CuentaId == cuentaId && c.CreadoEl >= desdeUtc && c.CreadoEl < hastaUtc, cancellationToken);
        comprobantes += await db.GuiasRemision.IgnoreQueryFilters().CountAsync(g => g.Empresa.CuentaId == cuentaId && g.CreadoEl >= desdeUtc && g.CreadoEl < hastaUtc, cancellationToken);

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
            .AnyAsync(a => a.Empresa.CuentaId == cuentaId && a.Empresa.Activo && a.UsuarioId == usuarioId && a.BajaEl == null, cancellationToken);
    }
}