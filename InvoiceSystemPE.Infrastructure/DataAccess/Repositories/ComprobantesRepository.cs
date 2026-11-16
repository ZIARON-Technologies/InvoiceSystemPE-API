using System.Globalization;
using System.Text.RegularExpressions;

using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Comprobantes. El filtro por empresa de <see cref="AppDbContext"/> se aplica solo: la API ve la empresa activa y el
/// Worker (sin filtro) todas.
/// </summary>
public sealed partial class ComprobantesRepository(AppDbContext db) : IRepositorioComprobantes
{
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>Un envío que quedó en "Enviado" más de este tiempo se considera interrumpido (el proceso se cayó).</summary>
    private static readonly TimeSpan EnvioInterrumpido = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public async Task<(List<Comprobante> Items, int Total)> BuscarAsync(FiltroComprobantes filtro, int pagina, int tamano, CancellationToken cancellationToken = default)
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
                // "F001-25": búsqueda exacta por serie y número.
                var serie = serieNumero.Groups[1].Value;
                var numero = int.Parse(serieNumero.Groups[2].Value, CultureInfo.InvariantCulture);
                consulta = consulta.Where(c => c.Serie == serie && c.Numero == numero);
            }
            else
            {
                var patron = $"%{texto.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
                consulta = db.Database.IsRelational()
                    ? consulta.Where(c => EF.Functions.Like(c.ClienteNumeroDocumento, patron)
                        || EF.Functions.Like(EF.Functions.Collate(c.ClienteNombre, SinTildes), patron))
                    : consulta.Where(c => c.ClienteNumeroDocumento.Contains(texto) || c.ClienteNombre.ToUpper().Contains(texto));
            }
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public Task<Comprobante?> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Comprobantes
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);

    /// <inheritdoc />
    public Task<List<Comprobante>> ListarNotasAsync(long documentoModificadoId, CancellationToken cancellationToken = default) =>
        db.Comprobantes.AsNoTracking()
            .Where(c => c.DocumentoModificadoId == documentoModificadoId)
            .OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Comprobante?> ObtenerPorClaveIdempotenciaAsync(string clave, CancellationToken cancellationToken = default) =>
        db.Comprobantes
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.ClaveIdempotencia == clave, cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// Incluye los que quedaron en "Enviado" por más de 10 minutos: el proceso que los enviaba se interrumpió y no
    /// se sabe si SUNAT los recibió. Al reenviarlos, si SUNAT ya los tenía, responde 1033.
    /// </remarks>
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
    public Task<Comprobante?> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Comprobantes
            .Include(c => c.Empresa).ThenInclude(e => e.Credencial)
            .Include(c => c.Items)
            .Include(c => c.Cuotas)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);

    /// <inheritdoc />
    public async Task<ITransaccion> IniciarTransaccionAsync(CancellationToken cancellationToken = default) =>
        db.Database.IsRelational()
            ? new Transaccion(await db.Database.BeginTransactionAsync(cancellationToken))
            : new Transaccion(null);   // El proveedor en memoria de las pruebas no tiene transacciones.

    /// <inheritdoc />
    public void Agregar(Comprobante comprobante) => db.Comprobantes.Add(comprobante);

    /// <inheritdoc />
    public void RegistrarEnvio(EnvioSunat envio) => db.EnviosSunat.Add(envio);

    /// <inheritdoc />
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

    [GeneratedRegex(@"^([A-Z0-9]{4})-0*(\d{1,8})$")]
    private static partial Regex SerieNumero();

    /// <summary>Envuelve la transacción de EF Core (o ninguna, en memoria).</summary>
    private sealed class Transaccion(IDbContextTransaction? transaccion) : ITransaccion
    {
        public Task ConfirmarAsync(CancellationToken cancellationToken = default) =>
            transaccion?.CommitAsync(cancellationToken) ?? Task.CompletedTask;

        public ValueTask DisposeAsync() => transaccion?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}