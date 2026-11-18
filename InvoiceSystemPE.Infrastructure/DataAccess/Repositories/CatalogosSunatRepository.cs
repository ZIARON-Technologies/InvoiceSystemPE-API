using System.Text.Json;

using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lee los catálogos SUNAT de las tablas maestras. Como cambian muy poco, se guardan en caché:
/// después de modificar una tabla, llamar a <see cref="Refrescar"/> o esperar a que venza la caché.
/// </summary>
public class CatalogosSunatRepository(AppDbContext contexto, IMemoryCache cache) : ICatalogosSunat
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Clave = "catalogos-sunat";

    /// <summary>
    /// Almacena el estado asociado a Duracion.
    /// </summary>
    private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CatalogoSunat> ObtenerAsync(string numero, CancellationToken cancellationToken = default)
    {
        return (await CargarAsync(cancellationToken)).Catalogos.GetValueOrDefault(numero);
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CatalogoSunatItem> BuscarAsync(string numero, string codigo, CancellationToken cancellationToken = default)
    {
        if (codigo is null)
        {
            return null;
        }

        var datos = await CargarAsync(cancellationToken);

        return datos.Indices.TryGetValue(numero, out var indice) ? indice.GetValueOrDefault(codigo) : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> EsValidoAsync(string numero, string codigo, DateOnly fecha, CancellationToken cancellationToken = default)
    {
        return (await BuscarAsync(numero, codigo, cancellationToken))?.EstaVigente(fecha) ?? false;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public void Refrescar()
    {
        cache.Remove(Clave);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Datos> CargarAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(Clave, out Datos datos) && datos is not null)
        {
            return datos;
        }

        var filas = await contexto.Catalogos.AsNoTracking()
            .Where(c => c.Activo)
            .Select(c => new
            {
                c.Numero,
                c.Nombre,
                Items = c.Items.Where(i => i.Activo).OrderBy(i => i.Orden)
                    .Select(i => new { i.Codigo, i.Descripcion, i.Extras, i.VigenteDesde, i.VigenteHasta })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var catalogos = filas.ToDictionary(
            c => c.Numero,
            c => new CatalogoSunat(c.Numero, c.Nombre, c.Items
                .Select(i => new CatalogoSunatItem(i.Codigo, i.Descripcion, LeerExtras(i.Extras), i.VigenteDesde, i.VigenteHasta))
                .ToList()),
            StringComparer.Ordinal);

        datos = new Datos(catalogos, catalogos.ToDictionary(
            c => c.Key,
            c => c.Value.Items.ToDictionary(i => i.Codigo, StringComparer.Ordinal),
            StringComparer.Ordinal));

        cache.Set(Clave, datos, Duracion);

        return datos;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="json">Valor de entrada 'json'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IReadOnlyDictionary<string, string> LeerExtras(string json)
    {
        return string.IsNullOrEmpty(json)
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>(JsonSerializer.Deserialize<Dictionary<string, string>>(json)!, StringComparer.OrdinalIgnoreCase);
    }

    private sealed record Datos(
        Dictionary<string, CatalogoSunat> Catalogos,
        Dictionary<string, Dictionary<string, CatalogoSunatItem>> Indices);
}