namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Distrito del Perú con su código de ubigeo del INEI.
/// </summary>
public sealed record UbigeoInei(string Codigo, string Departamento, string Provincia, string Distrito);

/// <summary>
/// DATOS SEMILLA de ubigeos (1 893 distritos, ver tools/ubigeo). La aplicación consulta la tabla <c>Ubigeo</c> a
/// través de <c>IUbigeos</c>; esta clase solo alimenta la carga inicial y las pruebas.
/// </summary>
public static class UbigeosInei
{

    /// <summary>
    /// Define el valor constante Recurso.
    /// </summary>
    private const string Recurso = "InvoiceSystemPE.Common.Catalogs.Data.ubigeo.tsv";

    /// <summary>
    /// Almacena el estado asociado a UbigeosCargados.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<UbigeoInei>> UbigeosCargados = new(Cargar);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public static IReadOnlyList<UbigeoInei> Todos
    {
        get
        {
            return UbigeosCargados.Value;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static IReadOnlyList<UbigeoInei> Cargar()
    {
        using var flujo = typeof(UbigeosInei).Assembly.GetManifestResourceStream(Recurso)
            ?? throw new InvalidOperationException($"No se encontró el recurso {Recurso}.");
        using var lector = new StreamReader(flujo);

        var lista = new List<UbigeoInei>();
        lector.ReadLine(); // encabezado
        while (lector.ReadLine() is { } linea)
        {
            var partes = linea.Split('\t');
            if (partes.Length == 4)
            {
                lista.Add(new UbigeoInei(partes[0], partes[1], partes[2], partes[3]));
            }
        }

        return lista;
    }
}