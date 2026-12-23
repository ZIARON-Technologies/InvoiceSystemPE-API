using InvoiceSystemPE.Common;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Signing;

/// <summary>
/// Firma digital XMLDSig de los documentos electrónicos, como la exige SUNAT:
/// <list type="bullet">
/// <item>Firma "enveloped" del documento completo (<c>Reference URI=""</c> con la transformación enveloped-signature).</item>
/// <item>Canonicalización C14N 1.0 (<c>http://www.w3.org/TR/2001/REC-xml-c14n-20010315</c>).</item>
/// <item>RSA con SHA-1 o SHA-256 (según <see cref="OpcionesSunat.AlgoritmoFirma"/>).</item>
/// <item>El certificado va en <c>ds:KeyInfo/ds:X509Data/ds:X509Certificate</c>.</item>
/// <item>La firma (<c>ds:Signature</c>, con su <c>Id</c>) se coloca en el primer <c>ext:ExtensionContent</c>.</item>
/// </list>
/// Reglas de SUNAT: hoja "Firma" del Excel de reglas de validación (errores 2076 a 2101).
/// </summary>
public static class FirmadorXml
{

    /// <summary>
    /// Define el valor constante NsExt.
    /// </summary>
    private const string NsExt = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

    /// <summary>
    /// Define el valor constante NsDs.
    /// </summary>
    private const string NsDs = SignedXml.XmlDsigNamespaceUrl;

    /// <summary>
    /// Almacena el estado asociado a Utf8SinBom.
    /// </summary>
    private static readonly UTF8Encoding Utf8SinBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Firma el documento y devuelve el XML firmado (UTF-8 sin BOM) y el valor del resumen (hash).
    /// </summary>
    /// <param name="documento">Documento UBL con un <c>ext:ExtensionContent</c> vacío donde va la firma.</param>
    /// <param name="certificado">Certificado con clave privada RSA.</param>
    /// <param name="idFirma">Id de <c>ds:Signature</c>; debe coincidir con la referencia de <c>cac:Signature</c>.</param>
    /// <param name="algoritmo"><c>SHA1</c> o <c>SHA256</c>.</param>
    /// <exception cref="ArgumentException">Si el certificado no tiene clave privada RSA o el XML no tiene dónde poner la firma.</exception>
    /// <returns>El resultado de la operación.</returns>
    public static (byte[] Xml, string Hash) Firmar(XDocument documento, X509Certificate2 certificado, string idFirma, string algoritmo = "SHA1")
    {
        ArgumentNullException.ThrowIfNull(documento);
        ArgumentNullException.ThrowIfNull(certificado);
        ArgumentException.ThrowIfNullOrWhiteSpace(idFirma);

        using var clave = certificado.GetRSAPrivateKey()
            ?? throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message115, nameof(certificado));

        // XmlDocument conserva los espacios tal cual: la firma se calcula sobre el texto exacto que se enviará.
        var xml = new XmlDocument { PreserveWhitespace = true };
        xml.LoadXml(documento.ToString(SaveOptions.DisableFormatting));

        var contenedor = xml.GetElementsByTagName("ExtensionContent", NsExt).OfType<XmlElement>().FirstOrDefault()
            ?? throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message116, nameof(documento));

        var (metodoFirma, metodoResumen) = Algoritmos(algoritmo);

        var firma = new SignedXml(xml) { SigningKey = clave };
        firma.Signature.Id = idFirma;
        firma.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
        firma.SignedInfo.SignatureMethod = metodoFirma;

        var referencia = new Reference(string.Empty) { DigestMethod = metodoResumen };
        referencia.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        firma.AddReference(referencia);

        var datosCertificado = new KeyInfo();
        datosCertificado.AddClause(new KeyInfoX509Data(certificado));
        firma.KeyInfo = datosCertificado;

        firma.ComputeSignature();
        contenedor.AppendChild(xml.ImportNode(firma.GetXml(), deep: true));

        var hash = Convert.ToBase64String(referencia.DigestValue ?? throw new CryptographicException(AppResponseMessages.TechnicalErrors.SignatureDigestUnavailable));

        return (Guardar(xml), hash);
    }

    /// <summary>
    /// Comprueba que el XML fue firmado con el certificado esperado y que no se alteró después. La firma se verifica con
    /// la llave pública de <paramref name="certificado"/>, no con la que viene dentro del XML: si no, cualquiera podría
    /// firmar con su propio certificado. No valida la cadena de confianza del certificado.
    /// </summary>
    /// <param name="contenido">XML firmado.</param>
    /// <param name="certificado">Certificado con el que se espera que esté firmado (basta su parte pública).</param>
    /// <returns><c>true</c> si la firma es de ese certificado y el contenido no cambió.</returns>
    public static bool EsFirmaValida(byte[] contenido, X509Certificate2 certificado)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        ArgumentNullException.ThrowIfNull(contenido);

        var xml = new XmlDocument { PreserveWhitespace = true };
        using (var lector = XmlReader.Create(new MemoryStream(contenido), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            xml.Load(lector);
        }

        var nodo = xml.GetElementsByTagName("Signature", NsDs).OfType<XmlElement>().FirstOrDefault();
        if (nodo is null)
        {
            return false;
        }

        var firma = new SignedXml(xml);
        firma.LoadXml(nodo);

        return firma.CheckSignature(certificado, verifySignatureOnly: true);
    }

    /// <summary>Valor de <c>ds:DigestValue</c> de un XML firmado (el hash del comprobante), o <c>null</c>.</summary>
    /// <param name="contenido">Valor de entrada 'contenido'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string LeerHash(byte[] contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        var documento = XDocument.Load(new MemoryStream(contenido));

        return documento.Descendants(XName.Get("DigestValue", NsDs)).FirstOrDefault()?.Value;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="algoritmo">Valor de entrada 'algoritmo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (string Firma, string Resumen) Algoritmos(string algoritmo)
    {
        return algoritmo.Trim().ToUpperInvariant() switch
        {
            "SHA1" => (SignedXml.XmlDsigRSASHA1Url, SignedXml.XmlDsigSHA1Url),
            "SHA256" => (SignedXml.XmlDsigRSASHA256Url, SignedXml.XmlDsigSHA256Url),
            _ => throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message018, (object)(algoritmo)), nameof(algoritmo))
        };
    }

    /// <summary>
    /// Serializa el documento firmado sin sangrías (no se debe tocar nada después de firmar).
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static byte[] Guardar(XmlDocument xml)
    {
        using var memoria = new MemoryStream();
        using (var escritor = XmlWriter.Create(memoria, new XmlWriterSettings { Encoding = Utf8SinBom, Indent = false }))
        {
            xml.Save(escritor);
        }

        return memoria.ToArray();
    }
}