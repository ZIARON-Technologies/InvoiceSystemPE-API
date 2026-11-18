using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta el catálogo N.° 25 directamente en la tabla maestra <c>ProductoSunat</c>.</summary>
public class ProductosSunatRepository(AppDbContext contexto) : IProductosSunat
{
    /// <summary>
    /// Intercalación de SQL Server que no distingue mayúsculas ni tildes.
    /// </summary>
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> EsValidoAsync(string codigo, CancellationToken cancellationToken = default)
    {
        if (!CodigosProductoSunat.TieneFormatoValido(codigo))
        {
            return false;
        }

        return codigo is CodigosProductoSunat.SinClasificar or CodigosProductoSunat.Otros
               || await contexto.ProductosSunat.AnyAsync(p => p.Codigo == codigo && p.Activo, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<string> DescripcionAsync(string codigo, CancellationToken cancellationToken = default)
    {
        return codigo is null
            ? null
            : await contexto.ProductosSunat.AsNoTracking()
                .Where(p => p.Codigo == codigo && p.Activo)
                .Select(p => p.Descripcion)
                .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default)
    {
        var palabras = (texto ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (palabras.Length == 0)
        {
            return [];
        }

        var consulta = contexto.ProductosSunat.AsNoTracking().Where(p => p.Activo);

        if (palabras.Length == 1 && palabras[0].All(char.IsAsciiDigit))
        {
            var inicio = palabras[0];
            consulta = consulta.Where(p => p.Codigo.StartsWith(inicio));
        }
        else
        {
            foreach (var palabra in palabras)
            {
                var patron = $"%{EscaparLike(palabra)}%";
                consulta = consulta.Where(p => EF.Functions.Like(EF.Functions.Collate(p.Descripcion, SinTildes), patron, "\\"));
            }
        }

        var filas = await consulta
            .OrderBy(p => p.Descripcion.Length).ThenBy(p => p.Codigo)
            .Take(Math.Clamp(maximo, 1, 100))
            .Select(p => new { p.Codigo, p.Descripcion })
            .ToListAsync(cancellationToken);

        return filas.Select(p => new KeyValuePair<string, string>(p.Codigo, p.Descripcion)).ToList();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string EscaparLike(string texto)
    {
        return texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
    }
}