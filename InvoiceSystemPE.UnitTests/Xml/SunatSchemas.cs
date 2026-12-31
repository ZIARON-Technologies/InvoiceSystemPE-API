using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Valida un XML contra los esquemas XSD oficiales de SUNAT (UBL 2.1), que están en
/// <c>docs/sunat/fuentes</c>. El ZIP se descomprime una vez en una carpeta temporal.
/// </summary>
internal static class SunatSchemas
{

    /// <summary>
    /// Define el valor constante Zip.
    /// </summary>
    private const string Zip = "Archivos XSD - 2.1 (28.02.2022).zip";

    /// <summary>
    /// Almacena el estado asociado a Factura.
    /// </summary>
    private static readonly Lazy<XmlSchemaSet> Invoice = new(() => Load("UBL-Invoice-2.1.xsd"));

    /// <summary>
    /// Almacena el estado asociado a CreditNote.
    /// </summary>
    private static readonly Lazy<XmlSchemaSet> CreditNote = new(() => Load("UBL-CreditNote-2.1.xsd"));

    /// <summary>
    /// Almacena el estado asociado a DebitNote.
    /// </summary>
    private static readonly Lazy<XmlSchemaSet> DebitNote = new(() => Load("UBL-DebitNote-2.1.xsd"));

    /// <summary>Esquema del resumen diario (RC), versión 2.0 de SUNAT.</summary>
    private static readonly Lazy<XmlSchemaSet> Summary = new(() => Load("UBLPE-SummaryDocuments-1.0.xsd", "/2.0/"));

    /// <summary>Esquema de la comunicación de baja (RA), versión 2.0 de SUNAT.</summary>
    private static readonly Lazy<XmlSchemaSet> Voiding = new(() => Load("UBLPE-VoidedDocuments-1.0.xsd", "/2.0/"));

    /// <summary>
    /// Devuelve los errores de validación del XML de una factura o boleta (vacío si es válido).
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IReadOnlyList<string> ValidateInvoice(XDocument xml)
    {
        return Validate(xml, Invoice.Value);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IReadOnlyList<string> ValidateCreditNote(XDocument xml)
    {
        return Validate(xml, CreditNote.Value);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IReadOnlyList<string> ValidateDebitNote(XDocument xml)
    {
        return Validate(xml, DebitNote.Value);
    }

    /// <summary>Valida un resumen diario contra el XSD de SUNAT.</summary>
    /// <param name="xml">XML sin firmar.</param>
    /// <returns>Los errores encontrados.</returns>
    public static IReadOnlyList<string> ValidateSummary(XDocument xml)
    {
        return Validate(xml, Summary.Value);
    }

    /// <summary>Valida una comunicación de baja contra el XSD de SUNAT.</summary>
    /// <param name="xml">XML sin firmar.</param>
    /// <returns>Los errores encontrados.</returns>
    public static IReadOnlyList<string> ValidateVoiding(XDocument xml)
    {
        return Validate(xml, Voiding.Value);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <param name="schema">Valor de entrada 'schema'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static List<string> Validate(XDocument xml, XmlSchemaSet schema)
    {
        // El XML aún no lleva firma; el esquema exige que ExtensionContent tenga contenido,
        // así que se valida una copia con un marcador en el lugar de la firma.
        var copy = new XDocument(xml);
        var content = copy.Descendants().First(e => e.Name.LocalName == "ExtensionContent");
        if (!content.HasElements)
        {
            content.Add(new XElement(XName.Get("FirmaPendiente", "urn:invoicesystempe:tests")));
        }

        var errors = new List<string>();
        copy.Validate(schema, (_, e) => errors.Add($"{e.Severity}: {e.Message}"));

        return errors;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="mainSchema">Valor de entrada 'mainSchema'.</param>
    /// <param name="version">Carpeta de la versión de los esquemas ("/2.1/" o "/2.0/").</param>
    /// <returns>El resultado de la operación.</returns>
    private static XmlSchemaSet Load(string mainSchema, string version = "/2.1/")
    {
        var folder = Path.Combine(Path.GetTempPath(), "InvoiceSystemPE-xsd-sunat");
        if (!Directory.Exists(folder))
        {
            ZipFile.ExtractToDirectory(Path.Combine(RepositoryRoot(), "docs", "sunat", "fuentes", Zip), folder);
        }

        var path = Directory.GetFiles(folder, mainSchema, SearchOption.AllDirectories)
            .Single(r => r.Replace('\\', '/').Contains(version));

        var schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
        schemas.Add(null, reader);
        schemas.Compile();

        return schemas;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "InvoiceSystemPE.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("No se encontró la raíz del repositorio (InvoiceSystemPE.sln).");
    }
}