using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Globalization;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Comprobantes. El filtro por empresa de <see cref="AppDbContext"/> se aplica solo: la API ve la empresa activa y el
/// Worker (sin filtro) todas.
/// </summary>
public sealed partial class ComprobantesRepository(AppDbContext db) : IRepositorioComprobantes
{

    /// <summary>
    /// Define el valor constante SinTildes.
    /// </summary>
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>
    /// Catálogo 01: factura.
    /// </summary>
    private const string TipoDocumentoFactura = InvoiceSystemPE.Common.Catalogs.TipoDocumento.Factura;

    /// <summary>
    /// Un envío que quedó en "Enviado" más de este tiempo se considera interrumpido (el proceso se cayó).
    /// </summary>
    private static readonly TimeSpan EnvioInterrumpido = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<(List<Comprobante> Items, int Total)> BuscarAsync(FiltroComprobantes filtro, int pagina, int tamano, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var consulta = db.Comprobantes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.TipoDocumento))
        {
            consulta = consulta.Where(c => c.TipoDocumento == filtro.TipoDocumento);
        }

        if (filtro.Estado is { } estado)
        {
            consulta = consulta.Where(c => c.Estado == estado);
        }

        if (filtro.Desde is { } desde)
        {
            var inicio = desde.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(c => c.FechaEmision >= inicio);
        }

        if (filtro.Hasta is { } hasta)
        {
            var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(c => c.FechaEmision < fin);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim().ToUpperInvariant();
            var serieNumero = SerieNumero().Match(texto);
            if (serieNumero.Success)
            {
                // "F001-25": ese comprobante y sus relacionados (las notas que lo modifican y, si es una nota,
                // el comprobante que modifica). Cada lista filtra después por su tipo.
                var serie = serieNumero.Groups[1].Value;
                var numero = int.Parse(serieNumero.Groups[2].Value, CultureInfo.InvariantCulture);
                consulta = consulta.Where(c => (c.Serie == serie && c.Numero == numero)
                    || (c.DocModificadoSerie == serie && c.DocModificadoNumero == numero)
                    || db.Comprobantes.Any(n => n.DocumentoModificadoId == c.Id && n.Serie == serie && n.Numero == numero));
            }
            else
            {
                var patron = $"%{texto.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
                consulta = db.Database.IsRelational()
                    ? consulta.Where(c => EF.Functions.Like(c.ClienteNumeroDocumento, patron)
                        || EF.Functions.Like(EF.Functions.Collate(c.ClienteNombre, SinTildes), patron))
                    : consulta.Where(c => c.ClienteNumeroDocumento.Contains(texto) || c.ClienteNombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase));
            }
        }

        if (filtro.Situacion is { } situacion)
        {
            consulta = FiltrarSituacion(consulta, situacion);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Comprobante> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .Include(c => c.Anticipos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="documentoModificadoId">Valor de entrada 'documentoModificadoId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Comprobante>> ListarNotasAsync(long documentoModificadoId, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes.AsNoTracking()
            .Where(c => c.DocumentoModificadoId == documentoModificadoId)
            .OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<long, SituacionComprobanteDatos>> ObtenerSituacionAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var resultado = new Dictionary<long, SituacionComprobanteDatos>();
        if (ids.Count == 0)
        {
            return resultado;
        }

        // Un comprobante se anula por baja (facturas y sus notas) o por resumen (boletas y sus notas): el lote más reciente manda.
        var bajas = await db.ComunicacionesBajaDetalles.AsNoTracking()
            .Where(d => ids.Contains(d.ComprobanteId))
            .Select(d => new LoteAnulacion(d.ComprobanteId, d.ComunicacionBajaId, d.ComunicacionBaja.Estado, d.ComunicacionBaja.Identificador, d.ComunicacionBaja.SunatMensaje))
            .ToListAsync(cancellationToken);
        var resumenes = await db.ResumenesDiariosDetalles.AsNoTracking()
            .Where(d => ids.Contains(d.ComprobanteId) && d.Condicion == CondicionResumen.Anular)
            .Select(d => new LoteAnulacion(d.ComprobanteId, d.ResumenDiarioId, d.ResumenDiario.Estado, d.ResumenDiario.Identificador, d.ResumenDiario.SunatMensaje))
            .ToListAsync(cancellationToken);
        var ultimas = bajas.Concat(resumenes)
            .GroupBy(l => l.ComprobanteId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.LoteId).First());

        // Notas vigentes (no rechazadas ni anuladas): pocas por comprobante, se traen una a una.
        var notas = await db.Comprobantes.AsNoTracking()
            .Where(c => c.DocumentoModificadoId != null && ids.Contains(c.DocumentoModificadoId.Value)
                && c.Estado != EstadoComprobante.Rechazado && c.Estado != EstadoComprobante.Anulado)
            .OrderBy(c => c.Id)
            .Select(c => new { Id = c.DocumentoModificadoId.Value, c.TipoDocumento, c.Total, c.MotivoCodigo, c.Serie, c.Numero })
            .ToListAsync(cancellationToken);

        foreach (var id in ultimas.Keys.Concat(notas.Select(n => n.Id)).Distinct())
        {
            ultimas.TryGetValue(id, out var lote);
            var creditos = notas.Where(n => n.Id == id && n.TipoDocumento == TipoDocumento.NotaCredito).ToList();
            var total = creditos.Find(n => MotivoNotaCredito.AnulaTotalmente(n.MotivoCodigo));
            resultado[id] = new SituacionComprobanteDatos(
                id,
                lote?.Estado,
                lote?.Identificador,
                lote?.Mensaje,
                creditos.Count,
                notas.Count(n => n.Id == id && n.TipoDocumento == TipoDocumento.NotaDebito))
            {
                TotalNotasCredito = creditos.Sum(n => n.Total),
                AnuladoConNota = total is null ? null : string.Create(CultureInfo.InvariantCulture, $"{total.Serie}-{total.Numero:00000000}")
            };
        }

        return resultado;
    }

    /// <summary>Filtra por notas vigentes o por el estado de la anulación.</summary>
    /// <param name="consulta">Consulta de comprobantes.</param>
    /// <param name="situacion">Situación pedida.</param>
    /// <returns>La consulta filtrada.</returns>
    private IQueryable<Comprobante> FiltrarSituacion(IQueryable<Comprobante> consulta, SituacionComprobanteFiltro situacion)
    {
        var notas = db.Comprobantes.Where(n => n.Estado != EstadoComprobante.Rechazado && n.Estado != EstadoComprobante.Anulado);
        var bajas = db.ComunicacionesBajaDetalles;
        var resumenes = db.ResumenesDiariosDetalles.Where(d => d.Condicion == CondicionResumen.Anular);
        var enProceso = consulta.Where(c =>
            bajas.Any(d => d.ComprobanteId == c.Id && d.ComunicacionBaja.Estado != EstadoEnvioLote.Rechazado && d.ComunicacionBaja.Estado != EstadoEnvioLote.Aceptado)
            || resumenes.Any(d => d.ComprobanteId == c.Id && d.ResumenDiario.Estado != EstadoEnvioLote.Rechazado && d.ResumenDiario.Estado != EstadoEnvioLote.Aceptado));

        return situacion switch
        {
            SituacionComprobanteFiltro.ConNotaCredito => consulta.Where(c => notas.Any(n => n.DocumentoModificadoId == c.Id && n.TipoDocumento == TipoDocumento.NotaCredito)),
            SituacionComprobanteFiltro.ConNotaDebito => consulta.Where(c => notas.Any(n => n.DocumentoModificadoId == c.Id && n.TipoDocumento == TipoDocumento.NotaDebito)),
            SituacionComprobanteFiltro.AnulacionEnProceso => enProceso.Where(c => c.Estado != EstadoComprobante.Anulado),
            // Rechazada: tiene un lote rechazado, ninguno en curso y no quedó anulado.
            _ => consulta.Where(c => c.Estado != EstadoComprobante.Anulado
                && (bajas.Any(d => d.ComprobanteId == c.Id && d.ComunicacionBaja.Estado == EstadoEnvioLote.Rechazado)
                    || resumenes.Any(d => d.ComprobanteId == c.Id && d.ResumenDiario.Estado == EstadoEnvioLote.Rechazado))
                && !bajas.Any(d => d.ComprobanteId == c.Id && d.ComunicacionBaja.Estado != EstadoEnvioLote.Rechazado && d.ComunicacionBaja.Estado != EstadoEnvioLote.Aceptado)
                && !resumenes.Any(d => d.ComprobanteId == c.Id && d.ResumenDiario.Estado != EstadoEnvioLote.Rechazado && d.ResumenDiario.Estado != EstadoEnvioLote.Aceptado))
        };
    }

    /// <summary>Un lote (baja o resumen) que anula un comprobante.</summary>
    /// <param name="ComprobanteId">Comprobante.</param>
    /// <param name="LoteId">Identificador interno del lote (mayor = más reciente).</param>
    /// <param name="Estado">Estado del lote.</param>
    /// <param name="Identificador">RA-… o RC-….</param>
    /// <param name="Mensaje">Mensaje de SUNAT.</param>
    private sealed record LoteAnulacion(long ComprobanteId, long LoteId, EstadoEnvioLote Estado, string Identificador, string Mensaje);

    /// <inheritdoc />
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Comprobante> ObtenerPorClaveIdempotenciaAsync(string clave, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .Include(c => c.Anticipos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.ClaveIdempotencia == clave, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Incluye los que quedaron en "Enviado" por más de 10 minutos: el proceso que los enviaba se interrumpió y no
    /// se sabe si SUNAT los recibió. Al reenviarlos, si SUNAT ya los tenía, responde 1033.
    /// </remarks>
    /// <param name="ahoraUtc">Valor de entrada 'ahoraUtc'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Guid>> ListarPorEnviarAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default)
    {
        var interrumpido = ahoraUtc - EnvioInterrumpido;

        return db.Comprobantes
            .Where(c => (c.Estado == EstadoComprobante.PendienteEnvio && (c.ProximoIntento == null || c.ProximoIntento <= ahoraUtc))
                || (c.Estado == EstadoComprobante.ErrorEnvio && c.ProximoIntento != null && c.ProximoIntento <= ahoraUtc)
                || (c.Estado == EstadoComprobante.Enviado && c.FechaEnvio != null && c.FechaEnvio < interrumpido))
            .OrderBy(c => c.Id)
            .Select(c => c.IdPublico)
            .Take(maximo)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Comprobante> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes
            .Include(c => c.Empresa).ThenInclude(e => e.Credencial)
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .Include(c => c.Anticipos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);
    }

    public Task<List<Comprobante>> ListarAnticiposDisponiblesAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default)
    {
        return db.Comprobantes.AsNoTracking()
            .Where(c => c.TipoDocumento == TipoDocumentoFactura && c.EsAnticipo
                && (c.Estado == EstadoComprobante.Aceptado || c.Estado == EstadoComprobante.AceptadoConObservaciones)
                && c.ClienteNumeroDocumento == clienteNumeroDocumento && c.Moneda == moneda
                && !db.ComprobantesAnticipos.Any(a => a.AnticipoId == c.Id
                    && a.Comprobante.Estado != EstadoComprobante.Rechazado && a.Comprobante.Estado != EstadoComprobante.Anulado))
            .OrderBy(c => c.FechaEmision).ThenBy(c => c.Id)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<Comprobante> UltimaVentaClienteAsync(string clienteNumeroDocumento, CancellationToken cancellationToken = default)
    {
        return VentasEmitidas(db.Comprobantes.AsNoTracking().Include(c => c.Items))
            .Where(c => c.ClienteNumeroDocumento == clienteNumeroDocumento)
            .OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<ItemFrecuente>> ItemsFrecuentesAsync(string moneda, DateTime desde, int maximo, CancellationToken cancellationToken = default)
    {
        var ventas = VentasEmitidas(db.Comprobantes.AsNoTracking()).Where(c => c.Moneda == moneda && c.FechaEmision >= desde);
        var grupos = await db.Set<ComprobanteItem>().AsNoTracking()
            .Where(i => ventas.Any(c => c.Id == i.ComprobanteId))
            .GroupBy(i => i.Descripcion)
            .Select(g => new { Descripcion = g.Key, Veces = g.Count(), UltimoId = g.Max(i => i.Id) })
            .OrderByDescending(g => g.Veces).ThenByDescending(g => g.UltimoId)
            .Take(maximo)
            .ToListAsync(cancellationToken);
        var ids = grupos.Select(g => g.UltimoId).ToList();
        var ultimos = await db.Set<ComprobanteItem>().AsNoTracking()
            .Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.PrecioUnitario, i.TipoAfectacionIgv })
            .ToDictionaryAsync(i => i.Id, cancellationToken);
        return [.. grupos.Select(g => new ItemFrecuente(g.Descripcion, ultimos[g.UltimoId].PrecioUnitario, ultimos[g.UltimoId].TipoAfectacionIgv, g.Veces))];
    }

    /// <summary>Facturas y boletas de venta ya emitidas: sin anticipos, borradores, rechazos ni anulaciones.</summary>
    private static IQueryable<Comprobante> VentasEmitidas(IQueryable<Comprobante> consulta)
    {
        return consulta.Where(c => (c.TipoDocumento == TipoDocumentoFactura || c.TipoDocumento == InvoiceSystemPE.Common.Catalogs.TipoDocumento.Boleta) && !c.EsAnticipo
            && c.Estado != EstadoComprobante.Borrador && c.Estado != EstadoComprobante.Rechazado && c.Estado != EstadoComprobante.Anulado);
    }

    /// <inheritdoc />
    /// <param name="anticipoId">Id interno de la factura de anticipo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> AnticipoAplicadoAsync(long anticipoId, CancellationToken cancellationToken = default)
    {
        return db.ComprobantesAnticipos.AnyAsync(a => a.AnticipoId == anticipoId
            && a.Comprobante.Estado != EstadoComprobante.Rechazado && a.Comprobante.Estado != EstadoComprobante.Anulado, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Comprobante>> ListarArchivosAsync(DateOnly desde, DateOnly hasta, int maximo, CancellationToken cancellationToken = default)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.Comprobantes.AsNoTracking().Where(x => x.FechaEmision >= inicio && x.FechaEmision < fin)
            .OrderBy(x => x.FechaEmision).ThenBy(x => x.Id).Take(maximo).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ITransaccion> IniciarTransaccionAsync(CancellationToken cancellationToken = default)
    {
        return db.Database.IsRelational()
            ? new Transaccion(await db.Database.BeginTransactionAsync(cancellationToken))
            : new Transaccion(null);
    }

    /// <inheritdoc />
    public async Task BloquearCuentaAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message028);
        }

        if (db.Database.IsSqlServer())
        {
            if (db.Database.CurrentTransaction is null)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message029);
            }

            var existe = await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").AsNoTracking().AnyAsync(cancellationToken);
            if (!existe)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message030);
            }
        }
    }

    /// <summary>
    /// Bloquea la cuenta dueña de la empresa durante la transacción (el mismo bloqueo que la emisión): así un pedido de
    /// baja repetido, o una nota emitida al mismo tiempo, esperan a que termine el otro y ven su resultado.
    /// </summary>
    /// <param name="empresaId">Empresa del comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se obtiene el bloqueo.</returns>
    public async Task BloquearCuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        var cuentaId = await db.Empresas.IgnoreQueryFilters().Where(e => e.Id == empresaId).Select(e => e.CuentaId).FirstOrDefaultAsync(cancellationToken);
        await BloquearCuentaAsync(cuentaId, cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    public void Agregar(Comprobante comprobante)
    {
        db.Comprobantes.Add(comprobante);
    }

    /// <inheritdoc />
    /// <param name="envio">Valor de entrada 'envio'.</param>
    public void RegistrarEnvio(EnvioSunat envio)
    {
        db.EnviosSunat.Add(envio);
    }

    /// <inheritdoc />
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^([A-Z0-9]{4})-0*(\d{1,8})$")]
    private static partial Regex SerieNumero();

    /// <summary>
    /// Envuelve la transacción de EF Core (o ninguna, en memoria).
    /// </summary>
    private sealed class Transaccion(IDbContextTransaction transaccion) : ITransaccion
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task ConfirmarAsync(CancellationToken cancellationToken = default)
        {
            return transaccion?.CommitAsync(cancellationToken) ?? Task.CompletedTask;
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        public ValueTask DisposeAsync()
        {
            return transaccion?.DisposeAsync() ?? ValueTask.CompletedTask;
        }
    }
}