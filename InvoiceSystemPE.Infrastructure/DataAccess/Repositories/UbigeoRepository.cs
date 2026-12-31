using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Ubigeos de la tabla maestra. Son pocos (unos 1 900) y casi no cambian: se leen una vez y se guardan en caché
/// 6 horas; la búsqueda se hace en memoria, sin distinguir tildes ni mayúsculas.
/// </summary>
public sealed class UbigeoRepository(AppDbContext db, IMemoryCache cache) : IUbigeoRepository
{

    /// <summary>
    /// Define el valor constante CacheKey.
    /// </summary>
    private const string CacheKey = "ubigeos";

    private sealed record Input(Ubigeo Ubigeo, string District, string Complete);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<Ubigeo>> SearchAsync(string text, int max, CancellationToken cancellationToken = default)
    {
        var searched = Normalize(text);
        if (searched.Length == 0)
        {
            return [];
        }

        var all = await AllAsync(cancellationToken);
        if (searched.All(char.IsAsciiDigit))
        {
            return [.. all.Where(e => e.Ubigeo.Code.StartsWith(searched, StringComparison.Ordinal)).Take(max).Select(e => e.Ubigeo)];
        }

        // Primero los distritos cuyo nombre empieza con lo escrito, luego el resto de coincidencias.
        return [.. all.Where(e => e.Complete.Contains(searched, StringComparison.Ordinal))
            .OrderBy(e => e.District.StartsWith(searched, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(e => e.District, StringComparer.Ordinal)
            .Take(max)
            .Select(e => e.Ubigeo)];
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Ubigeo> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        return (await AllAsync(cancellationToken)).FirstOrDefault(e => e.Ubigeo.Code == code)?.Ubigeo;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<List<Input>> AllAsync(CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync(CacheKey, async input =>
        {
            input.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            var ubigeos = await db.Ubigeos.AsNoTracking().OrderBy(u => u.Code).ToListAsync(cancellationToken);
            return ubigeos.Select(u => new Input(u, Normalize(u.District), Normalize($"{u.District} {u.Province} {u.Department}"))).ToList();
        }));
    }

    /// <summary>
    /// Mayúsculas, sin tildes y sin espacios repetidos.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static string Normalize(string text)
    {
        var decomposed = (text ?? string.Empty).Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            if (!char.IsWhiteSpace(c) || (sb.Length > 0 && sb[^1] != ' '))
            {
                sb.Append(char.IsWhiteSpace(c) ? ' ' : c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}