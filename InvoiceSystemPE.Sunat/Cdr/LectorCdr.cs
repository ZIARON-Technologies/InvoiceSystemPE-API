using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Sunat;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Cdr;

/// <summary>
/// Lo que dice la constancia de recepción (CDR) de SUNAT.
/// </summary>
/// <param name="CodigoRespuesta"><c>cbc:ResponseCode</c>: 0 aceptado; 2000 a 3999 rechazado.</param>
/// <param name="Descripcion"><c>cbc:Description</c>, por ejemplo "La Factura numero F001-1, ha sido aceptada".</param>
/// <param name="Observaciones">Notas del CDR (<c>cbc:Note</c>) con el formato "código - descripción".</param>
/// <param name="Referencia">Serie y número del comprobante al que responde (<c>cbc:ReferenceID</c>).</param>
public sealed record ContenidoCdr(int CodigoRespuesta, string Descripcion, IReadOnlyList<ObservacionSunat> Observaciones, string Referencia, string EnlaceQr = null);

/// <summary>
/// Lee el CDR (UBL <c>ApplicationResponse</c>) que devuelve SUNAT dentro de un ZIP. Estructura según el
/// Manual del programador: <c>cac:DocumentResponse/cac:Response</c> con <c>cbc:ResponseCode</c> y
/// <c>cbc:Description</c>, y las observaciones en <c>cbc:Note</c>.
/// </summary>
public static partial class LectorCdr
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
    public static ContenidoCdr Leer(byte[] xmlCdr)
    {
        ArgumentNullException.ThrowIfNull(xmlCdr);

        XDocument documento;
        using (var lector = XmlReader.Create(new MemoryStream(xmlCdr), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            documento = XDocument.Load(lector);
        }

        var respuesta = documento.Descendants(Cac + "DocumentResponse").Elements(Cac + "Response").FirstOrDefault()
            ?? throw new FormatException(AppResponseMessages.TechnicalErrors.Message111);

        var textoCodigo = respuesta.Element(Cbc + "ResponseCode")?.Value.Trim();
        if (!int.TryParse(textoCodigo, out var codigo))
        {
            throw new FormatException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message016, (object)(textoCodigo)));
        }

        var descripcion = respuesta.Element(Cbc + "Description")?.Value.Trim() ?? string.Empty;
        var referencia = respuesta.Element(Cbc + "ReferenceID")?.Value.Trim();

        // Las notas son hijas directas de ApplicationResponse.
        var observaciones = documento.Root.Elements(Cbc + "Note")
            .Select(n => LeerObservacion(n.Value))
            .Where(o => o is not null)
            .Select(o => o)
            .ToList();

        // En la GRE, SUNAT devuelve el enlace de consulta para el QR en DocumentReference/DocumentDescription.
        var enlace = documento.Descendants(Cac + "DocumentResponse").Elements(Cac + "DocumentReference")
            .Elements(Cbc + "DocumentDescription").Select(d => d.Value.Trim())
            .FirstOrDefault(d => d.StartsWith("http", StringComparison.OrdinalIgnoreCase));

        return new ContenidoCdr(codigo, descripcion, observaciones, referencia, enlace);
    }

    /// <summary>
    /// Convierte "4287 - El precio unitario…" en código y mensaje. Sin código, usa "0000".
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ObservacionSunat LeerObservacion(string texto)
    {
        var limpio = texto.Trim();
        if (limpio.Length == 0)
        {
            return null;
        }

        var coincidencia = CodigoYMensaje().Match(limpio);

        return coincidencia.Success
            ? new ObservacionSunat(coincidencia.Groups[1].Value.PadLeft(4, '0'), coincidencia.Groups[2].Value.Trim())
            : new ObservacionSunat("0000", limpio);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex(@"^(\d{1,4})\s*-\s*(.*)$", RegexOptions.Singleline)]
    private static partial Regex CodigoYMensaje();
}