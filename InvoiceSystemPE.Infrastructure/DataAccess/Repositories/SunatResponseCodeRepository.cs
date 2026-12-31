using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Frozen;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Códigos de retorno de SUNAT de la tabla maestra. Son unos 2 000 y cambian poco: se leen una vez y se guardan
/// en caché 1 hora, así una corrección en la base se ve sin reiniciar.
/// </summary>
public sealed class SunatResponseCodeRepository(AppDbContext db, IMemoryCache cache) : ISunatResponseCodeRepository
{
    /// <summary>
    /// Clave de la caché.
    /// </summary>
    private const string CacheKey = "sunat-response-codes";

    /// <summary>
    /// Busca la descripción oficial del código en la caché, cargándola de la base si hace falta.
    /// </summary>
    /// <param name="code">Código normalizado de cuatro dígitos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La descripción, o <c>null</c> si el código no está.</returns>
    public async Task<string> GetDescriptionAsync(string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var codes = await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            var rows = await db.SunatResponseCodes.AsNoTracking().Where(x => x.Active)
                .Select(x => new { x.Code, x.Description }).ToListAsync(cancellationToken);

            return rows.ToFrozenDictionary(x => x.Code.TrimEnd(' '), x => x.Description, StringComparer.Ordinal);
        });

        return codes is not null && codes.TryGetValue(code, out var description) ? description : null;
    }
}