using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lee los catálogos SUNAT de las tablas maestras. Como cambian muy poco, se guardan en caché:
/// después de modificar una tabla, llamar a <see cref="Refresh"/> o esperar a que venza la caché.
/// </summary>
public class SunatCatalogRepository(AppDbContext context, IMemoryCache cache) : ISunatCatalogRepository
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string CacheKey = "sunat-catalogs";

    /// <summary>
    /// Almacena el estado asociado a Duracion.
    /// </summary>
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatCatalogData> GetAsync(string number, CancellationToken cancellationToken = default)
    {
        return (await LoadAsync(cancellationToken)).Catalogs.GetValueOrDefault(number);
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatCatalogDataItem> SearchAsync(string number, string code, CancellationToken cancellationToken = default)
    {
        if (code is null)
        {
            return null;
        }

        var data = await LoadAsync(cancellationToken);

        return data.Indexes.TryGetValue(number, out var index) ? index.GetValueOrDefault(code) : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> IsValidAsync(string number, string code, DateOnly date, CancellationToken cancellationToken = default)
    {
        return (await SearchAsync(number, code, cancellationToken))?.IsCurrent(date) ?? false;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public void Refresh()
    {
        cache.Remove(CacheKey);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Data> LoadAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out Data data) && data is not null)
        {
            return data;
        }

        var rows = await context.Catalogs.AsNoTracking()
            .Where(c => c.Active)
            .Select(c => new
            {
                c.Number,
                c.Name,
                Items = c.Items.Where(i => i.Active).OrderBy(i => i.Order)
                    .Select(i => new { i.Code, i.Description, i.Extras, i.ValidFrom, i.ValidUntil })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var catalogs = rows.ToDictionary(
            c => c.Number,
            c => new SunatCatalogData(c.Number, c.Name, [.. c.Items.Select(i => new SunatCatalogDataItem(i.Code, i.Description, ReadExtras(i.Extras), i.ValidFrom, i.ValidUntil))]),
            StringComparer.Ordinal);

        data = new Data(catalogs, catalogs.ToDictionary(
            c => c.Key,
            c => c.Value.Items.ToDictionary(i => i.Code, StringComparer.Ordinal),
            StringComparer.Ordinal));

        cache.Set(CacheKey, data, Duration);

        return data;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="json">Valor de entrada 'json'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Dictionary<string, string> ReadExtras(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        return new Dictionary<string, string>(JsonSerializer.Deserialize<Dictionary<string, string>>(json), StringComparer.OrdinalIgnoreCase);
    }

    private sealed record Data(Dictionary<string, SunatCatalogData> Catalogs, Dictionary<string, Dictionary<string, SunatCatalogDataItem>> Indexes);
}