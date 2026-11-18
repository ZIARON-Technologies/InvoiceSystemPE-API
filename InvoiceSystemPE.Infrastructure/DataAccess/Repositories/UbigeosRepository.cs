using System.Globalization;
using System.Text;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Ubigeos de la tabla maestra. Son pocos (unos 1 900) y casi no cambian: se leen una vez y se guardan en caché
/// 6 horas; la búsqueda se hace en memoria, sin distinguir tildes ni mayúsculas.
/// </summary>
public sealed class UbigeosRepository(AppDbContext db, IMemoryCache cache) : IUbigeos
{

    /// <summary>
    /// Define el valor constante ClaveCache.
    /// </summary>
    private const string ClaveCache = "ubigeos";

    private sealed record Entrada(Ubigeo Ubigeo, string Distrito, string Completo);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<Ubigeo>> BuscarAsync(string texto, int maximo, CancellationToken cancellationToken = default)
    {
        var buscado = Normalizar(texto);
        if (buscado.Length == 0)
        {
            return [];
        }

        var todos = await TodosAsync(cancellationToken);
        if (buscado.All(char.IsAsciiDigit))
        {
            return todos.Where(e => e.Ubigeo.Codigo.StartsWith(buscado, StringComparison.Ordinal)).Take(maximo).Select(e => e.Ubigeo).ToList();
        }

        // Primero los distritos cuyo nombre empieza con lo escrito, luego el resto de coincidencias.
        return todos.Where(e => e.Completo.Contains(buscado, StringComparison.Ordinal))
            .OrderBy(e => e.Distrito.StartsWith(buscado, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(e => e.Distrito, StringComparer.Ordinal)
            .Take(maximo)
            .Select(e => e.Ubigeo)
            .ToList();
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Ubigeo> ObtenerAsync(string codigo, CancellationToken cancellationToken = default)
    {
        return (await TodosAsync(cancellationToken)).FirstOrDefault(e => e.Ubigeo.Codigo == codigo)?.Ubigeo;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<List<Entrada>> TodosAsync(CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync(ClaveCache, async entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            var ubigeos = await db.Ubigeos.AsNoTracking().OrderBy(u => u.Codigo).ToListAsync(cancellationToken);
            return ubigeos.Select(u => new Entrada(u, Normalizar(u.Distrito), Normalizar($"{u.Distrito} {u.Provincia} {u.Departamento}"))).ToList();
        }))!;
    }

    /// <summary>
    /// Mayúsculas, sin tildes y sin espacios repetidos.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static string Normalizar(string texto)
    {
        var descompuesto = (texto ?? string.Empty).Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            if (!char.IsWhiteSpace(c) || (sb.Length > 0 && sb[^1] != ' '))
            {
                sb.Append(char.IsWhiteSpace(c) ? ' ' : c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}