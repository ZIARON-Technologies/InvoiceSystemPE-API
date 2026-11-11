using System.Text.Json;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

/// <summary>
/// Carga inicial de las tablas maestras de catálogos SUNAT (Catalogo, CatalogoItem y ProductoSunat) con
/// los datos oficiales incluidos en <c>InvoiceSystemPE.Common</c>.
/// Solo AGREGA lo que falta: nunca modifica ni borra filas existentes, así que respeta los cambios
/// hechos a mano en las tablas y se puede ejecutar las veces que haga falta.
/// </summary>
public class CatalogosInitializer(AppDbContext contexto, ILogger<CatalogosInitializer> logger)
{
    private const int TamanoLote = 5000;

    public sealed record Resultado(int Catalogos, int Items, int Productos);

    public async Task<Resultado> CargarAsync(CancellationToken cancellationToken = default)
    {
        var (catalogos, items) = await CargarCatalogosAsync(cancellationToken);
        var productos = await CargarProductosAsync(cancellationToken);

        logger.LogInformation(
            "Catálogos SUNAT: se agregaron {Catalogos} catálogos, {Items} códigos y {Productos} códigos de producto.",
            catalogos, items, productos);

        return new Resultado(catalogos, items, productos);
    }

    private async Task<(int Catalogos, int Items)> CargarCatalogosAsync(CancellationToken cancellationToken)
    {
        var existentes = await contexto.Catalogos.Include(c => c.Items).ToDictionaryAsync(c => c.Numero, cancellationToken);
        int nuevosCatalogos = 0, nuevosItems = 0;

        foreach (var origen in CatalogosSunat.Todos)
        {
            if (!existentes.TryGetValue(origen.Numero, out var catalogo))
            {
                catalogo = new CatalogoEntity { Numero = origen.Numero, Nombre = origen.Nombre };
                contexto.Catalogos.Add(catalogo);
                nuevosCatalogos++;
            }

            var codigos = catalogo.Items.Select(i => i.Codigo).ToHashSet(StringComparer.Ordinal);
            var orden = catalogo.Items.Count;

            foreach (var item in origen.Items.Where(i => !codigos.Contains(i.Codigo)))
            {
                catalogo.Items.Add(new CatalogoItemEntity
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

    private async Task<int> CargarProductosAsync(CancellationToken cancellationToken)
    {
        var existentes = (await contexto.ProductosSunat.Select(p => p.Codigo).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var faltantes = CodigosProductoSunat.Todos
            .Where(p => !existentes.Contains(p.Key))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => new ProductoSunatEntity { Codigo = p.Key, Descripcion = p.Value })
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
