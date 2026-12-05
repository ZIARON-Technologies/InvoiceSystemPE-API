using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

/// <summary>
/// Carga inicial de las tablas maestras de catálogos SUNAT (Catalogo, CatalogoItem, ProductoSunat y Ubigeo) con
/// los datos oficiales incluidos en <c>InvoiceSystemPE.Common</c>.
/// Solo AGREGA lo que falta: nunca modifica ni borra filas existentes, así que respeta los cambios
/// hechos a mano en las tablas y se puede ejecutar las veces que haga falta.
/// </summary>
public class CatalogosInitializer(AppDbContext contexto, ILogger<CatalogosInitializer> logger)
{

    /// <summary>
    /// Define el valor constante TamanoLote.
    /// </summary>
    private const int TamanoLote = 5000;

    public sealed record Resultado(int Catalogos, int Items, int Productos, int Ubigeos);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado> CargarAsync(CancellationToken cancellationToken = default)
    {
        var (catalogos, items) = await CargarCatalogosAsync(cancellationToken);
        var productos = await CargarProductosAsync(cancellationToken);
        var ubigeos = await CargarUbigeosAsync(cancellationToken);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Catálogos SUNAT: se agregaron {Catalogos} catálogos, {Items} códigos, {Productos} códigos de producto y {Ubigeos} ubigeos.", catalogos, items, productos, ubigeos);
        }

        return new Resultado(catalogos, items, productos, ubigeos);
    }

    /// <summary>Ubigeos del INEI (tabla <c>Ubigeo</c>): solo agrega los códigos que faltan.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<int> CargarUbigeosAsync(CancellationToken cancellationToken)
    {
        // SQL Server devuelve los códigos CHAR(6) rellenados con espacios; se comparan sin ese relleno.
        var existentes = (await contexto.Ubigeos.Select(u => u.Codigo).ToListAsync(cancellationToken))
            .Select(codigo => codigo.TrimEnd(' ')).ToHashSet(StringComparer.Ordinal);
        var faltantes = UbigeosInei.Todos.Where(u => !existentes.Contains(u.Codigo))
            .Select(u => new Ubigeo { Codigo = u.Codigo, Departamento = u.Departamento, Provincia = u.Provincia, Distrito = u.Distrito })
            .ToList();

        if (faltantes.Count > 0)
        {
            contexto.Ubigeos.AddRange(faltantes);
            await contexto.SaveChangesAsync(cancellationToken);
        }

        return faltantes.Count;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(int Catalogos, int Items)> CargarCatalogosAsync(CancellationToken cancellationToken)
    {
        var existentes = await contexto.Catalogos.Include(c => c.Items).ToDictionaryAsync(c => c.Numero, cancellationToken);
        int nuevosCatalogos = 0, nuevosItems = 0;

        foreach (var origen in CatalogosSunat.Todos)
        {
            if (!existentes.TryGetValue(origen.Numero, out var catalogo))
            {
                catalogo = new Catalogo { Numero = origen.Numero, Nombre = origen.Nombre };
                contexto.Catalogos.Add(catalogo);
                nuevosCatalogos++;
            }

            var codigos = catalogo.Items.Select(i => i.Codigo).ToHashSet(StringComparer.Ordinal);
            var orden = catalogo.Items.Count;

            foreach (var item in origen.Items.Where(i => !codigos.Contains(i.Codigo)))
            {
                catalogo.Items.Add(new CatalogoItem
                {
                    Codigo = item.Codigo,
                    Descripcion = item.Descripcion,
                    Extras = item.Extras.Count > 0 ? JsonSerializer.Serialize(item.Extras) : null,
                    VigenteDesde = item.VigenteDesde,
                    VigenteHasta = item.VigenteHasta,
                    Orden = ++orden,
                });
                nuevosItems++;
            }
        }

        await contexto.SaveChangesAsync(cancellationToken);

        return (nuevosCatalogos, nuevosItems);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<int> CargarProductosAsync(CancellationToken cancellationToken)
    {
        var existentes = (await contexto.ProductosSunat.Select(p => p.Codigo).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var faltantes = CodigosProductoSunat.Todos
            .Where(p => !existentes.Contains(p.Key))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => new ProductoSunat { Codigo = p.Key, Descripcion = p.Value })
            .ToList();

        if (faltantes.Count == 0)
        {
            return 0;
        }

        var detectarCambios = contexto.ChangeTracker.AutoDetectChangesEnabled;
        contexto.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            foreach (var lote in faltantes.Chunk(TamanoLote))
            {
                contexto.ProductosSunat.AddRange(lote);
                await contexto.SaveChangesAsync(cancellationToken);
                contexto.ChangeTracker.Clear();
            }
        }
        finally
        {
            contexto.ChangeTracker.AutoDetectChangesEnabled = detectarCambios;
        }

        return faltantes.Count;
    }
}