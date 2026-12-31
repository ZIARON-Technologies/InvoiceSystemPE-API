using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Sunat;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Cdr;

/// <summary>
/// Lee el CDR (UBL <c>ApplicationResponse</c>) que devuelve SUNAT dentro de un ZIP. Estructura según el
/// Manual del programador: <c>cac:DocumentResponse/cac:Response</c> con <c>cbc:ResponseCode</c> y
/// <c>cbc:Description</c>, y las observaciones en <c>cbc:Note</c>.
/// </summary>
public static partial class CdrReader
{

    /// <summary>
    /// Almacena el estado asociado a Cac.
    /// </summary>
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Cbc.
    /// </summary>
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>
    /// Interpreta el XML del CDR.
    /// </summary>
    /// <exception cref="FormatException">Si el XML no es un CDR (no trae <c>cbc:ResponseCode</c> numérico).</exception>
    /// <param name="xmlCdr">Valor de entrada 'xmlCdr'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static CdrContent Read(byte[] xmlCdr)
    {
        ArgumentNullException.ThrowIfNull(xmlCdr);

        XDocument document;
        using (var reader = XmlReader.Create(new MemoryStream(xmlCdr), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            document = XDocument.Load(reader);
        }

        var response = document.Descendants(Cac + "DocumentResponse").Elements(Cac + "Response").FirstOrDefault()
            ?? throw new FormatException(AppResponseMessages.TechnicalErrors.Message111);

        var codeText = response.Element(Cbc + "ResponseCode")?.Value.Trim();
        if (!int.TryParse(codeText, out var code))
        {
            throw new FormatException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message016, (object)(codeText)));
        }

        var description = response.Element(Cbc + "Description")?.Value.Trim() ?? string.Empty;
        var reference = response.Element(Cbc + "ReferenceID")?.Value.Trim();

        // Las notas son hijas directas de ApplicationResponse.
        var observations = document.Root.Elements(Cbc + "Note")
            .Select(n => ReadObservation(n.Value))
            .Where(o => o is not null)
            .Select(o => o)
            .ToList();

        // En la GRE, SUNAT devuelve el enlace de consulta para el QR en DocumentReference/DocumentDescription.
        var link = document.Descendants(Cac + "DocumentResponse").Elements(Cac + "DocumentReference")
            .Elements(Cbc + "DocumentDescription").Select(d => d.Value.Trim())
            .FirstOrDefault(d => d.StartsWith("http", StringComparison.OrdinalIgnoreCase));

        return new CdrContent(code, description, observations, reference, link);
    }

    /// <summary>
    /// Convierte "4287 - El precio unitario…" en código y mensaje. Sin código, usa "0000".
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SunatObservation ReadObservation(string text)
    {
        var clean = text.Trim();
        if (clean.Length == 0)
        {
            return null;
        }

        var match = MessageYCode().Match(clean);

        return match.Success
            ? new SunatObservation(match.Groups[1].Value.PadLeft(4, '0'), match.Groups[2].Value.Trim())
            : new SunatObservation("0000", clean);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^(\d{1,4})\s*-\s*(.*)$", RegexOptions.Singleline)]
    private static partial Regex MessageYCode();
}