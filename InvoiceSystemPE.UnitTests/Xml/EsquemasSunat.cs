using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Valida un XML contra los esquemas XSD oficiales de SUNAT (UBL 2.1), que están en
/// <c>docs/sunat/fuentes</c>. El ZIP se descomprime una vez en una carpeta temporal.
/// </summary>
internal static class EsquemasSunat
{
    private const string Zip = "Archivos XSD - 2.1 (28.02.2022).zip";
    private static readonly Lazy<XmlSchemaSet> Factura = new(() => Cargar("UBL-Invoice-2.1.xsd"));
    private static readonly Lazy<XmlSchemaSet> NotaCredito = new(() => Cargar("UBL-CreditNote-2.1.xsd"));
    private static readonly Lazy<XmlSchemaSet> NotaDebito = new(() => Cargar("UBL-DebitNote-2.1.xsd"));

    /// <summary>Devuelve los errores de validación del XML de una factura o boleta (vacío si es válido).</summary>
    public static IReadOnlyList<string> ValidarFactura(XDocument xml)
        => Validar(xml, Factura.Value);

    public static IReadOnlyList<string> ValidarNotaCredito(XDocument xml)
        => Validar(xml, NotaCredito.Value);

    public static IReadOnlyList<string> ValidarNotaDebito(XDocument xml)
        => Validar(xml, NotaDebito.Value);

    private static IReadOnlyList<string> Validar(XDocument xml, XmlSchemaSet esquema)
    {
        // El XML aún no lleva firma; el esquema exige que ExtensionContent tenga contenido,
        // así que se valida una copia con un marcador en el lugar de la firma.
        var copia = new XDocument(xml);
        var contenido = copia.Descendants().First(e => e.Name.LocalName == "ExtensionContent");
        if (!contenido.HasElements)
        {
            contenido.Add(new XElement(XName.Get("FirmaPendiente", "urn:invoicesystempe:pruebas")));
        }

        var errores = new List<string>();
        copia.Validate(esquema, (_, e) => errores.Add($"{e.Severity}: {e.Message}"));
        return errores;
    }

    private static XmlSchemaSet Cargar(string esquemaPrincipal)
    {
        var carpeta = Path.Combine(Path.GetTempPath(), "InvoiceSystemPE-xsd-sunat");
        if (!Directory.Exists(carpeta))
        {
            ZipFile.ExtractToDirectory(Path.Combine(RaizDelRepositorio(), "docs", "sunat", "fuentes", Zip), carpeta);
        }

        var ruta = Directory.GetFiles(carpeta, esquemaPrincipal, SearchOption.AllDirectories)
            .Single(r => r.Replace('\\', '/').Contains("/2.1/"));

        var esquemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
        using var lector = XmlReader.Create(ruta, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
        esquemas.Add(null, lector);
        esquemas.Compile();
        return esquemas;
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "InvoiceSystemPE.sln")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró la raíz del repositorio (InvoiceSystemPE.sln).");
    }
}