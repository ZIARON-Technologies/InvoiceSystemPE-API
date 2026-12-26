using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

using System.Globalization;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lotes RA/RC, aislados por el filtro de empresa del contexto.
/// </summary>
public sealed class LotesSunatRepository(AppDbContext db) : IRepositorioLotesSunat
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Comprobante> ObtenerComprobanteAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes.Include(x => x.Items).FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> AnulacionEnProcesoAsync(long comprobanteId, CancellationToken cancellationToken = default)
    {
        // Rechazado y Aceptado son respuestas finales; Generado, Enviado y ErrorEnvio siguen en curso.
        return await db.ComunicacionesBajaDetalles.AnyAsync(d => d.ComprobanteId == comprobanteId
                && d.ComunicacionBaja.Estado != EstadoEnvioLote.Rechazado && d.ComunicacionBaja.Estado != EstadoEnvioLote.Aceptado, cancellationToken)
            || await db.ResumenesDiariosDetalles.AnyAsync(d => d.ComprobanteId == comprobanteId && d.Condicion == CondicionResumen.Anular
                && d.ResumenDiario.Estado != EstadoEnvioLote.Rechazado && d.ResumenDiario.Estado != EstadoEnvioLote.Aceptado, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<int> SiguienteCorrelativoAsync(int empresaId, DateOnly fecha, bool baja, CancellationToken cancellationToken = default)
    {
        var mayor = baja
            ? await db.ComunicacionesBaja.Where(x => x.EmpresaId == empresaId && x.FechaGeneracion == fecha).MaxAsync(x => (int?)x.Correlativo, cancellationToken)
            : await db.ResumenesDiarios.Where(x => x.EmpresaId == empresaId && x.FechaGeneracion == fecha).MaxAsync(x => (int?)x.Correlativo, cancellationToken);

        return (mayor ?? 0) + 1;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resumen">Valor de entrada 'resumen'.</param>
    public void Agregar(ResumenDiario resumen)
    {
        db.ResumenesDiarios.Add(resumen);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    public void Agregar(ComunicacionBaja baja)
    {
        db.ComunicacionesBaja.Add(baja);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var resumenes = await db.ResumenesDiarios.AsNoTracking().OrderByDescending(x => x.FechaGeneracion)
            .Select(x => new
            {
                Lote = new LoteSunatResumen(x.Identificador, "RC", x.FechaReferencia, x.FechaGeneracion, x.Estado, x.Ticket, x.SunatCodigo, x.SunatMensaje),
                x.CreadoEl,
                x.FechaRespuesta,
                Comprobantes = x.Detalles.OrderBy(d => d.Id).Select(d => new { d.Comprobante.TipoDocumento, d.Comprobante.Serie, d.Comprobante.Numero }).ToList()
            })
            .ToListAsync(cancellationToken);
        var bajas = await db.ComunicacionesBaja.AsNoTracking().OrderByDescending(x => x.FechaGeneracion)
            .Select(x => new
            {
                Lote = new LoteSunatResumen(x.Identificador, "RA", x.FechaReferencia, x.FechaGeneracion, x.Estado, x.Ticket, x.SunatCodigo, x.SunatMensaje),
                x.CreadoEl,
                x.FechaRespuesta,
                Comprobantes = x.Detalles.OrderBy(d => d.Id).Select(d => new { d.Comprobante.TipoDocumento, d.Comprobante.Serie, d.Comprobante.Numero }).ToList()
            })
            .ToListAsync(cancellationToken);

        return resumenes.Concat(bajas)
            .Select(x => x.Lote with
            {
                // Se guardan en UTC; el panel muestra la hora de Perú, como la fecha de emisión.
                FechaSolicitud = x.CreadoEl + HoraPeru.DiferenciaUtc,
                FechaRespuesta = x.FechaRespuesta + HoraPeru.DiferenciaUtc,
                Comprobantes = x.Comprobantes
                    .Select(c => new ComprobanteLote(c.TipoDocumento, $"{c.Serie}-{c.Numero.ToString("D8", CultureInfo.InvariantCulture)}"))
                    .ToList()
            })
            .OrderByDescending(x => x.FechaSolicitud)
            .ToList();
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<LoteSunatDetalle> ObtenerAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var resumen = await db.ResumenesDiarios.Include(x => x.Detalles).ThenInclude(x => x.Comprobante).FirstOrDefaultAsync(x => x.Identificador == identificador, cancellationToken);
        if (resumen is not null)
        {
            return new(resumen.Identificador, "RC", resumen.FechaReferencia, resumen.FechaGeneracion, resumen.Estado, resumen.Ticket, resumen.SunatCodigo, resumen.SunatMensaje, [.. resumen.Detalles.Select(x => x.Comprobante.Serie + "-" + x.Comprobante.Numero)]);
        }
        var baja = await db.ComunicacionesBaja.Include(x => x.Detalles).ThenInclude(x => x.Comprobante).FirstOrDefaultAsync(x => x.Identificador == identificador, cancellationToken);

        return baja is null ? null : new(baja.Identificador, "RA", baja.FechaReferencia, baja.FechaGeneracion, baja.Estado, baja.Ticket, baja.SunatCodigo, baja.SunatMensaje, baja.Detalles.Select(x => x.Comprobante.Serie + "-" + x.Comprobante.Numero).ToList());
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<ResumenDiario>> ListarResumenesPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default)
    {
        return await db.ResumenesDiarios.IgnoreQueryFilters().Include(x => x.Empresa).ThenInclude(x => x.Credencial).Include(x => x.Detalles).ThenInclude(x => x.Comprobante)
            .Where(x => x.Estado == EstadoEnvioLote.Generado || (x.Estado == EstadoEnvioLote.Enviado && x.Ticket != null) || (x.Estado == EstadoEnvioLote.ErrorEnvio && (x.ProximoIntento == null || x.ProximoIntento <= ahora)))
            .OrderBy(x => x.FechaGeneracion).Take(maximo).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<ComunicacionBaja>> ListarBajasPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default)
    {
        return await db.ComunicacionesBaja.IgnoreQueryFilters().Include(x => x.Empresa).ThenInclude(x => x.Credencial).Include(x => x.Detalles).ThenInclude(x => x.Comprobante)
            .Where(x => x.Estado == EstadoEnvioLote.Generado || (x.Estado == EstadoEnvioLote.Enviado && x.Ticket != null) || (x.Estado == EstadoEnvioLote.ErrorEnvio && (x.ProximoIntento == null || x.ProximoIntento <= ahora)))
            .OrderBy(x => x.FechaGeneracion).Take(maximo).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await db.SaveChangesAsync(cancellationToken) > 0;
    }
}