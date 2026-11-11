using System.Text.Json;

namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// DATOS SEMILLA de los catálogos de códigos de SUNAT (Anexo N.° 8), tomados del archivo oficial de
/// reglas de validación. La aplicación NO debe consultar esta clase: la fuente son las tablas
/// <c>Catalogo</c> y <c>CatalogoSunatItem</c>, a través de <c>ICatalogosSunat</c>. Esta clase solo alimenta
/// la carga inicial de las tablas y las pruebas.
/// Los datos están en <c>Catalogs/Data/anexo8.json</c> y se regeneran con
/// <c>tools/catalogos/generar_catalogos.py</c> cuando SUNAT publica una nueva versión.
/// </summary>
public static class CatalogosSunat
{
    private const string Recurso = "InvoiceSystemPE.Common.Catalogs.Data.anexo8.json";

    private static readonly Lazy<Datos> _datos = new(Cargar);

    /// <summary>Documento de SUNAT del que se tomaron los catálogos.</summary>
    public static string Fuente => _datos.Value.Fuente;

    public static IReadOnlyCollection<CatalogoSunat> Todos => _datos.Value.Catalogos.Values;

    /// <param name="numero">Número del catálogo con dos dígitos: "01", "07", "51"…</param>
    public static CatalogoSunat Obtener(string numero) =>
        _datos.Value.Catalogos.TryGetValue(numero, out var catalogo)
            ? catalogo
            : throw new KeyNotFoundException($"No existe el catálogo SUNAT N.° {numero}.");

    public static CatalogoSunatItem? Buscar(string numero, string? codigo) =>
        codigo is not null
        && _datos.Value.Catalogos.TryGetValue(numero, out var catalogo)
        && _datos.Value.Indices[numero].TryGetValue(codigo, out var item)
            ? item
            : null;

    /// <summary>Indica si el código existe en el catálogo, sin considerar fechas de vigencia.</summary>
    public static bool Existe(string numero, string? codigo) => Buscar(numero, codigo) is not null;

    /// <summary>Indica si el código existe y está vigente en la fecha indicada (fecha de emisión).</summary>
    public static bool EsValido(string numero, string? codigo, DateOnly fecha) =>
        Buscar(numero, codigo)?.EstaVigente(fecha) ?? false;

    public static string? Descripcion(string numero, string? codigo) => Buscar(numero, codigo)?.Descripcion;

    private static Datos Cargar()
    {
        using var stream = typeof(CatalogosSunat).Assembly.GetManifestResourceStream(Recurso)
                           ?? throw new InvalidOperationException($"No se encontró el recurso {Recurso}.");
        using var json = JsonDocument.Parse(stream);
        var raiz = json.RootElement;

        var catalogos = new Dictionary<string, CatalogoSunat>(StringComparer.Ordinal);
        var indices = new Dictionary<string, Dictionary<string, CatalogoSunatItem>>(StringComparer.Ordinal);

        foreach (var c in raiz.GetProperty("catalogos").EnumerateArray())
        {
            var items = new List<CatalogoSunatItem>();
            foreach (var i in c.GetProperty("items").EnumerateArray())
            {
                var extras = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (i.TryGetProperty("extras", out var e))
                {
                    foreach (var propiedad in e.EnumerateObject())
                    {
                        extras[propiedad.Name] = propiedad.Value.GetString() ?? string.Empty;
                    }
                }

                items.Add(new CatalogoSunatItem(
                    i.GetProperty("codigo").GetString()!,
                    i.GetProperty("descripcion").GetString()!,
                    extras,
                    LeerFecha(i, "vigenteDesde"),
                    LeerFecha(i, "vigenteHasta")));
            }

            var numero = c.GetProperty("numero").GetString()!;
            catalogos[numero] = new CatalogoSunat(numero, c.GetProperty("nombre").GetString()!, items);
            indices[numero] = items.ToDictionary(x => x.Codigo, StringComparer.Ordinal);
        }

        return new Datos(raiz.GetProperty("fuente").GetString()!, catalogos, indices);
    }

    private static DateOnly? LeerFecha(JsonElement item, string propiedad) =>
        item.TryGetProperty(propiedad, out var valor) ? DateOnly.ParseExact(valor.GetString()!, "yyyy-MM-dd") : null;

    private sealed record Datos(
        string Fuente,
        Dictionary<string, CatalogoSunat> Catalogos,
        Dictionary<string, Dictionary<string, CatalogoSunatItem>> Indices);
}