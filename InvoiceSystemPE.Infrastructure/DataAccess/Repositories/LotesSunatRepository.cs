using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Lotes RA/RC, aislados por el filtro de empresa del contexto.</summary>
public sealed class LotesSunatRepository(AppDbContext db) : IRepositorioLotesSunat
{
    public Task<Comprobante?> ObtenerComprobanteAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Comprobantes.Include(x => x.Items).FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);

    public async Task<int> SiguienteCorrelativoAsync(int empresaId, DateOnly fecha, bool baja, CancellationToken cancellationToken = default)
    {
        var mayor = baja
            ? await db.ComunicacionesBaja.Where(x => x.EmpresaId == empresaId && x.FechaGeneracion == fecha).MaxAsync(x => (int?)x.Correlativo, cancellationToken)
            : await db.ResumenesDiarios.Where(x => x.EmpresaId == empresaId && x.FechaGeneracion == fecha).MaxAsync(x => (int?)x.Correlativo, cancellationToken);
        return (mayor ?? 0) + 1;
    }

    public void Agregar(ResumenDiario resumen) => db.ResumenesDiarios.Add(resumen);
    public void Agregar(ComunicacionBaja baja) => db.ComunicacionesBaja.Add(baja);

    public async Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var resumenes = await db.ResumenesDiarios.OrderByDescending(x => x.FechaGeneracion).Select(x => new LoteSunatResumen(x.Identificador, "RC", x.FechaReferencia, x.FechaGeneracion, x.Estado, x.Ticket, x.SunatCodigo, x.SunatMensaje)).ToListAsync(cancellationToken);
        var bajas = await db.ComunicacionesBaja.OrderByDescending(x => x.FechaGeneracion).Select(x => new LoteSunatResumen(x.Identificador, "RA", x.FechaReferencia, x.FechaGeneracion, x.Estado, x.Ticket, x.SunatCodigo, x.SunatMensaje)).ToListAsync(cancellationToken);
        return resumenes.Concat(bajas).OrderByDescending(x => x.FechaGeneracion).ThenByDescending(x => x.Identificador).ToList();
    }

    public async Task<LoteSunatDetalle?> ObtenerAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var resumen = await db.ResumenesDiarios.Include(x => x.Detalles).ThenInclude(x => x.Comprobante).FirstOrDefaultAsync(x => x.Identificador == identificador, cancellationToken);
        if (resumen is not null)
            return new(resumen.Identificador, "RC", resumen.FechaReferencia, resumen.FechaGeneracion, resumen.Estado, resumen.Ticket, resumen.SunatCodigo, resumen.SunatMensaje, resumen.Detalles.Select(x => x.Comprobante.Serie + "-" + x.Comprobante.Numero).ToList());
        var baja = await db.ComunicacionesBaja.Include(x => x.Detalles).ThenInclude(x => x.Comprobante).FirstOrDefaultAsync(x => x.Identificador == identificador, cancellationToken);
        return baja is null ? null : new(baja.Identificador, "RA", baja.FechaReferencia, baja.FechaGeneracion, baja.Estado, baja.Ticket, baja.SunatCodigo, baja.SunatMensaje, baja.Detalles.Select(x => x.Comprobante.Serie + "-" + x.Comprobante.Numero).ToList());
    }

    public async Task<IReadOnlyList<ResumenDiario>> ListarResumenesPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default) =>
        await db.ResumenesDiarios.IgnoreQueryFilters().Include(x => x.Empresa).ThenInclude(x => x.Credencial).Include(x => x.Detalles).ThenInclude(x => x.Comprobante)
            .Where(x => x.Estado == EstadoEnvioLote.Generado || (x.Estado == EstadoEnvioLote.Enviado && x.Ticket != null) || (x.Estado == EstadoEnvioLote.ErrorEnvio && (x.ProximoIntento == null || x.ProximoIntento <= ahora)))
            .OrderBy(x => x.FechaGeneracion).Take(maximo).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ComunicacionBaja>> ListarBajasPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default) =>
        await db.ComunicacionesBaja.IgnoreQueryFilters().Include(x => x.Empresa).ThenInclude(x => x.Credencial).Include(x => x.Detalles).ThenInclude(x => x.Comprobante)
            .Where(x => x.Estado == EstadoEnvioLote.Generado || (x.Estado == EstadoEnvioLote.Enviado && x.Ticket != null) || (x.Estado == EstadoEnvioLote.ErrorEnvio && (x.ProximoIntento == null || x.ProximoIntento <= ahora)))
            .OrderBy(x => x.FechaGeneracion).Take(maximo).ToListAsync(cancellationToken);
    public async Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default) => await db.SaveChangesAsync(cancellationToken) > 0;
}