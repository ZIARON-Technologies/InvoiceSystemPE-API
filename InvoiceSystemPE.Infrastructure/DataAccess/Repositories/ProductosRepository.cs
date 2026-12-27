using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Productos de la empresa activa; el filtro global de empresa se aplica desde el contexto.
/// </summary>
public sealed class ProductosRepository(AppDbContext db) : IRepositorioProductos
{

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(List<Producto> Items, int Total)> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default, string tipoAfectacionIgv = null)
    {
        var consulta = db.Productos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tipoAfectacionIgv))
        {
            // "1x" gravado, "2x" exonerado, "3x" inafecto: se filtra por la familia del código.
            var familia = tipoAfectacionIgv.Trim()[..1];
            consulta = consulta.Where(p => p.TipoAfectacionIgv.StartsWith(familia));
        }

        if (!incluirInactivos)
        {
            consulta = consulta.Where(p => p.Activo);
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            var buscado = texto.Trim().ToUpperInvariant();
            consulta = db.Database.IsRelational()
                ? consulta.Where(p => EF.Functions.Like(p.Codigo, patron) || EF.Functions.Like(p.Descripcion, patron))
                : consulta.Where(p => p.Codigo.Contains(buscado, StringComparison.CurrentCultureIgnoreCase) || p.Descripcion.Contains(buscado, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(p => p.Descripcion).ThenBy(p => p.Codigo)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Producto> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Productos.FirstOrDefaultAsync(p => p.IdPublico == idPublico, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="exceptoId">Valor de entrada 'exceptoId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    /// <inheritdoc />
    public Task<List<Producto>> BuscarParaItemsAsync(IReadOnlyCollection<string> codigos, IReadOnlyCollection<string> descripciones, CancellationToken cancellationToken = default)
    {
        // SQL Server compara sin distinguir mayúsculas; en memoria (pruebas) se normaliza igual que al guardar.
        return db.Productos.Where(p => codigos.Contains(p.Codigo) || descripciones.Contains(p.Descripcion)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> UltimoCodigoAutomaticoAsync(string prefijo, CancellationToken cancellationToken = default)
    {
        var codigos = await db.Productos.AsNoTracking().Where(p => p.Codigo.StartsWith(prefijo)).Select(p => p.Codigo).ToListAsync(cancellationToken);
        return codigos.Select(c => int.TryParse(c[prefijo.Length..], out var numero) ? numero : 0).DefaultIfEmpty(0).Max();
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, (int Ventas, DateTime? UltimaVenta)>> VentasAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var filas = await db.Set<ComprobanteItem>().AsNoTracking()
            .Where(i => i.ProductoId != null && ids.Contains(i.ProductoId.Value)
                && i.Comprobante.Estado != Common.Enums.EstadoComprobante.Rechazado && i.Comprobante.Estado != Common.Enums.EstadoComprobante.Anulado)
            .GroupBy(i => i.ProductoId!.Value)
            .Select(g => new { Id = g.Key, Ventas = g.Select(i => i.ComprobanteId).Distinct().Count(), Ultima = g.Max(i => (DateTime?)i.Comprobante.FechaEmision) })
            .ToListAsync(cancellationToken);

        return filas.ToDictionary(f => f.Id, f => (f.Ventas, f.Ultima));
    }

    public Task<bool> ExisteCodigoAsync(string codigo, int? exceptoId, CancellationToken cancellationToken = default)
    {
        return db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != exceptoId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="producto">Valor de entrada 'producto'.</param>
    public void Agregar(Producto producto)
    {
        db.Productos.Add(producto);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}