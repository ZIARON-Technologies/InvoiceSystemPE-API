using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta el catálogo N.° 25 directamente en la tabla maestra <c>SunatProduct</c>.</summary>
public class SunatProductRepository(AppDbContext context) : ISunatProductRepository
{
    /// <summary>
    /// Intercalación de SQL Server que no distingue mayúsculas ni tildes.
    /// </summary>
    private const string WithoutAccents = "Latin1_General_CI_AI";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> IsValidAsync(string code, CancellationToken cancellationToken = default)
    {
        if (!SunatProductCodes.HasValidFormat(code))
        {
            return false;
        }

        return code is SunatProductCodes.WithoutClassify or SunatProductCodes.Others
               || await context.SunatProducts.AnyAsync(p => p.Code == code && p.Active, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<string> DescriptionAsync(string code, CancellationToken cancellationToken = default)
    {
        return code is null
            ? null
            : await context.SunatProducts.AsNoTracking()
                .Where(p => p.Code == code && p.Active)
                .Select(p => p.Description)
                .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<KeyValuePair<string, string>>> SearchAsync(string text, int max = 20, CancellationToken cancellationToken = default)
    {
        var words = (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return [];
        }

        var query = context.SunatProducts.AsNoTracking().Where(p => p.Active);

        if (words.Length == 1 && words[0].All(char.IsAsciiDigit))
        {
            var start = words[0];
            query = query.Where(p => p.Code.StartsWith(start));
        }
        else
        {
            foreach (var word in words)
            {
                var pattern = $"%{EscapeLike(word)}%";
                query = query.Where(p => EF.Functions.Like(EF.Functions.Collate(p.Description, WithoutAccents), pattern, "\\"));
            }
        }

        var rows = await query
            .OrderBy(p => p.Description.Length).ThenBy(p => p.Code)
            .Take(Math.Clamp(max, 1, 100))
            .Select(p => new { p.Code, p.Description })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(p => new KeyValuePair<string, string>(p.Code, p.Description))];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string EscapeLike(string text)
    {
        return text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
    }
}