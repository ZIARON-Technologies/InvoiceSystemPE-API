using System.Collections.Frozen;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// DATOS SEMILLA del catálogo N.° 25: código de producto SUNAT (clasificador UNSPSC v14, 8 dígitos).
/// La aplicación NO debe consultar esta clase: la fuente es la tabla <c>ProductoSunat</c>, a través de
/// <c>IProductosSunat</c>. Esta clase solo alimenta la carga inicial de la tabla y las pruebas.
/// En facturas, boletas y notas el código es opcional, pero si se envía debe ser válido:
/// SUNAT lo observa hoy y lo rechazará (ERR-3496) desde el 01/01/2027.
/// </summary>
public static class CodigosProductoSunat
{
    private const string Recurso = "InvoiceSystemPE.Common.Catalogs.Data.catalogo25.tsv.gz";

    /// <summary>Valores genéricos que SUNAT acepta sin buscarlos en el catálogo.</summary>
    public const string SinClasificar = "00000000";
    public const string Otros = "99999999";

    private static readonly Lazy<FrozenDictionary<string, string>> _codigos = new(Cargar);

    public static int Cantidad => _codigos.Value.Count;

    /// <summary>Todos los códigos con su descripción (para la carga inicial de la tabla maestra).</summary>
    public static IReadOnlyDictionary<string, string> Todos => _codigos.Value;

    /// <summary>Comprueba el formato que exige SUNAT, sin consultar el catálogo: 8 dígitos y al menos a nivel de clase.</summary>
    public static bool TieneFormatoValido(string? codigo) =>
        codigo is { Length: 8 } && codigo.All(char.IsAsciiDigit)
        && (codigo is SinClasificar or Otros || !codigo.EndsWith("0000", StringComparison.Ordinal));

    public static bool Existe(string? codigo) => codigo is not null && _codigos.Value.ContainsKey(codigo);

    public static string? Descripcion(string? codigo) =>
        codigo is not null && _codigos.Value.TryGetValue(codigo, out var descripcion) ? descripcion : null;

    /// <summary>
    /// Valida el código como lo hace SUNAT: 8 dígitos, al menos a nivel de clase (no termina en "0000")
    /// y existente en el catálogo, salvo los valores genéricos.
    /// </summary>
    public static bool EsValido(string? codigo)
    {
        if (codigo is null || codigo.Length != 8 || !codigo.All(char.IsAsciiDigit))
        {
            return false;
        }

        if (codigo is SinClasificar or Otros)
        {
            return true;
        }

        return !codigo.EndsWith("0000", StringComparison.Ordinal) && Existe(codigo);
    }

    /// <summary>Busca productos por texto (sin distinguir mayúsculas ni tildes) o por inicio de código.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Buscar(string texto, int maximo = 20)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return [];
        }

        var palabras = Normalizar(texto).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var esCodigo = palabras.Length == 1 && palabras[0].All(char.IsAsciiDigit);

        return _codigos.Value
            .Where(x => esCodigo
                ? x.Key.StartsWith(palabras[0], StringComparison.Ordinal)
                : palabras.All(p => Normalizar(x.Value).Contains(p, StringComparison.Ordinal)))
            .OrderBy(x => x.Value.Length).ThenBy(x => x.Key, StringComparer.Ordinal)
            .Take(maximo)
            .ToList();
    }

    private static string Normalizar(string texto)
    {
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        return sb.ToString();
    }

    private static FrozenDictionary<string, string> Cargar()
    {
        using var stream = typeof(CodigosProductoSunat).Assembly.GetManifestResourceStream(Recurso)
                           ?? throw new InvalidOperationException($"No se encontró el recurso {Recurso}.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);

        var codigos = new Dictionary<string, string>(60_000, StringComparer.Ordinal);
        while (reader.ReadLine() is { } linea)
        {
            var tab = linea.IndexOf('\t');
            if (tab > 0)
            {
                codigos[linea[..tab]] = linea[(tab + 1)..];
            }
        }

        return codigos.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
