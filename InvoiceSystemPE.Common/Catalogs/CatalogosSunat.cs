using System.Globalization;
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

    /// <summary>
    /// Define el valor constante Recurso.
    /// </summary>
    private const string Recurso = "InvoiceSystemPE.Common.Catalogs.Data.anexo8.json";

    /// <summary>
    /// Almacena el estado asociado a DatosCargados.
    /// </summary>
    private static readonly Lazy<Datos> DatosCargados = new(Cargar);

    /// <summary>
    /// Documento de SUNAT del que se tomaron los catálogos.
    /// </summary>
    public static string Fuente
    {
        get
        {
            return DatosCargados.Value.FuenteDocumento;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public static IReadOnlyCollection<CatalogoSunat> Todos
    {
        get
        {
            return DatosCargados.Value.Catalogos.Values;
        }
    }

    /// <param name="numero">Número del catálogo con dos dígitos: "01", "07", "51"…</param>
    /// <returns>El resultado de la operación.</returns>
    public static CatalogoSunat Obtener(string numero)
    {
        return DatosCargados.Value.Catalogos.TryGetValue(numero, out var catalogo)
            ? catalogo
            : throw new KeyNotFoundException($"No existe el catálogo SUNAT N.° {numero}.");
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static CatalogoSunatItem Buscar(string numero, string codigo)
    {
        return codigo is not null
        && DatosCargados.Value.Catalogos.TryGetValue(numero, out _)
        && DatosCargados.Value.Indices[numero].TryGetValue(codigo, out var item)
            ? item
            : null;
    }

    /// <summary>
    /// Indica si el código existe en el catálogo, sin considerar fechas de vigencia.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool Existe(string numero, string codigo)
    {
        return Buscar(numero, codigo) is not null;
    }

    /// <summary>
    /// Indica si el código existe y está vigente en la fecha indicada (fecha de emisión).
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsValido(string numero, string codigo, DateOnly fecha)
    {
        return Buscar(numero, codigo)?.EstaVigente(fecha) ?? false;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Descripcion(string numero, string codigo)
    {
        return Buscar(numero, codigo)?.Descripcion;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="item">Valor de entrada 'item'.</param>
    /// <param name="propiedad">Valor de entrada 'propiedad'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static DateOnly? LeerFecha(JsonElement item, string propiedad)
    {
        return item.TryGetProperty(propiedad, out var valor) ? DateOnly.ParseExact(valor.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
    }

    private sealed record Datos(
        string FuenteDocumento,
        Dictionary<string, CatalogoSunat> Catalogos,
        Dictionary<string, Dictionary<string, CatalogoSunatItem>> Indices);
}