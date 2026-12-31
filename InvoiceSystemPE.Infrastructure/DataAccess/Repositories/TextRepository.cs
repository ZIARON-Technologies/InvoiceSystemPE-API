using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Idiomas y textos de la base. Se guardan en caché 1 minuto: un texto editado en la base se ve en ese tiempo, sin
/// desplegar ni reiniciar.
/// </summary>
public sealed class TextRepository(AppDbContext db, IMemoryCache cache) : ITextRepository
{
    /// <summary>
    /// Tiempo que se guardan los textos en caché.
    /// </summary>
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Idiomas activos, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas disponibles.</returns>
    public async Task<IReadOnlyList<LanguageOption>> GetLanguagesAsync(CancellationToken cancellationToken = default)
    {
        var languages = await cache.GetOrCreateAsync("languages", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            return await db.Languages.AsNoTracking().Where(l => l.Active)
                .OrderByDescending(l => l.IsDefault).ThenBy(l => l.Code)
                .Select(l => new LanguageOption(l.Code, l.Name, l.IsDefault))
                .ToListAsync(cancellationToken);
        });

        return languages ?? [];
    }

    /// <summary>
    /// Textos de un área en un idioma activo, completados con el idioma por defecto donde falte la traducción.
    /// </summary>
    /// <param name="languageCode">Código BCP 47 del idioma.</param>
    /// <param name="area">Área de los textos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos, o <c>null</c> si el idioma no está disponible.</returns>
    public async Task<TextCollection> GetTextsAsync(string languageCode, string area, CancellationToken cancellationToken = default)
    {
        var languages = await GetLanguagesAsync(cancellationToken);
        var language = languages.FirstOrDefault(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase));
        if (language is null)
        {
            return null;
        }

        var fallback = languages.FirstOrDefault(l => l.IsDefault)?.Code ?? LanguageCodes.Default;

        return await cache.GetOrCreateAsync($"texts:{language.Code}:{area}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var rows = await db.TextTranslations.AsNoTracking()
                .Where(t => t.TextEntry.Area == area && (t.Language.Code == language.Code || t.Language.Code == fallback))
                .Select(t => new { t.TextEntry.Key, Language = t.Language.Code, t.Value })
                .ToListAsync(cancellationToken);

            var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in rows.Where(r => r.Language == fallback))
            {
                texts[row.Key] = row.Value;
            }

            foreach (var row in rows.Where(r => r.Language == language.Code))
            {
                texts[row.Key] = row.Value;
            }

            return new TextCollection(language.Code, Fingerprint(texts), texts);
        });
    }

    /// <summary>
    /// Huella corta del contenido, que cambia si cambia cualquier texto.
    /// </summary>
    /// <param name="texts">Textos ordenados por clave.</param>
    /// <returns>Los primeros 16 caracteres del SHA-256 en hexadecimal.</returns>
    private static string Fingerprint(SortedDictionary<string, string> texts)
    {
        var content = new StringBuilder();
        foreach (var (key, value) in texts)
        {
            content.Append(key).Append('\u001f').Append(value).Append('\u001e');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content.ToString())))[..16].ToLowerInvariant();
    }
}