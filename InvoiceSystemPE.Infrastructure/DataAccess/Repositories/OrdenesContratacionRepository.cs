using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste solicitudes comerciales con protección contra reintentos concurrentes.</summary>
public sealed class OrdenesContratacionRepository(AppDbContext db) : IRepositorioOrdenesContratacion
{
    /// <inheritdoc />
    public Task<OrdenContratacion> ObtenerParaActualizarAsync(int cuentaId, Guid ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<OrdenContratacion>().Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.IdPublico == ordenId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<OrdenConPago> Items, int Total)> ListarAsync(int cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<OrdenContratacion>().AsNoTracking().Where(x => x.CuentaId == cuentaId);
        var total = await consulta.CountAsync(cancellationToken);
        var ordenes = await consulta.OrderByDescending(x => x.CreadoEl).ThenByDescending(x => x.Id).Skip((numeroPagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);
        var ids = ordenes.Select(x => x.Id).ToArray();
        var redenciones = await db.Set<RedencionCupon>().AsNoTracking().Include(x => x.Cupon).Where(x => x.CuentaId == cuentaId && ids.Contains(x.OrdenId)).ToListAsync(cancellationToken);
        var intentos = await db.Set<IntentoPago>().AsNoTracking().Where(x => ids.Contains(x.OrdenContratacionId)).ToListAsync(cancellationToken);
        var idsIntentos = intentos.Select(x => x.Id).ToArray();
        var pagos = await db.Set<PagoVerificado>().AsNoTracking().Where(x => idsIntentos.Contains(x.IntentoPagoId)).ToListAsync(cancellationToken);
        var idsPagos = pagos.Select(x => x.Id).ToArray();
        var vouchers = await db.Set<VoucherTransferencia>().AsNoTracking().Include(x => x.DestinoTransferencia).Where(x => x.CuentaId == cuentaId && ids.Contains(x.OrdenContratacionId)).ToListAsync(cancellationToken);
        var idsVouchers = vouchers.Select(x => x.Id).ToArray();
        var periodos = await db.Set<PeriodoContratado>().AsNoTracking().Where(x => x.CuentaId == cuentaId && (x.PagoVerificadoId != null && idsPagos.Contains(x.PagoVerificadoId.Value) || x.VoucherTransferenciaId != null && idsVouchers.Contains(x.VoucherTransferenciaId.Value) || x.OrdenCambioSinCobroId != null && ids.Contains(x.OrdenCambioSinCobroId.Value))).ToListAsync(cancellationToken);
        var items = ordenes.Select(orden =>
        {
            var intento = intentos.FirstOrDefault(x => x.OrdenContratacionId == orden.Id);
            var pago = intento is null ? null : pagos.FirstOrDefault(x => x.IntentoPagoId == intento.Id);
            var voucher = vouchers.FirstOrDefault(x => x.OrdenContratacionId == orden.Id);
            var periodo = periodos.FirstOrDefault(x => pago is not null && x.PagoVerificadoId == pago.Id || voucher is not null && x.VoucherTransferenciaId == voucher.Id || x.OrdenCambioSinCobroId == orden.Id);

            return new OrdenConPago(orden, intento, pago, periodo, redenciones.FirstOrDefault(x => x.OrdenId == orden.Id), voucher);
        }).ToList();

        return (items, total);
    }

    /// <inheritdoc />
    public Task<OrdenContratacion> BuscarPorClaveAsync(int cuentaId, Guid clave, CancellationToken cancellationToken = default)
    {
        return db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.ClaveIdempotencia == clave, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<OrdenContratacion> CrearAsync(OrdenContratacion orden, CancellationToken cancellationToken = default)
    {
        db.Set<OrdenContratacion>().Add(orden);
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return orden;
        }
        catch (DbUpdateException)
        {
            db.Entry(orden).State = EntityState.Detached;
            var existente = await BuscarPorClaveAsync(orden.CuentaId, orden.ClaveIdempotencia, cancellationToken);
            if (existente is null)
            {
                throw;
            }

            return existente;
        }
    }
}