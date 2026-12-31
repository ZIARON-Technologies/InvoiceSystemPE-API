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
/// <item>RSA con SHA-1 o SHA-256 (según <see cref="SunatOptions.SignatureAlgorithm"/>).</item>
/// <item>El certificado va en <c>ds:KeyInfo/ds:X509Data/ds:X509Certificate</c>.</item>
/// <item>La firma (<c>ds:Signature</c>, con su <c>Id</c>) se coloca en el primer <c>ext:ExtensionContent</c>.</item>
/// </list>
/// Reglas de SUNAT: hoja "Firma" del Excel de reglas de validación (errores 2076 a 2101).
/// </summary>
public static class XmlSigner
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
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Firma el documento y devuelve el XML firmado (UTF-8 sin BOM) y el valor del resumen (hash).
    /// </summary>
    /// <param name="document">Documento UBL con un <c>ext:ExtensionContent</c> vacío donde va la firma.</param>
    /// <param name="certificate">Certificado con clave privada RSA.</param>
    /// <param name="idSignature">Id de <c>ds:Signature</c>; debe coincidir con la referencia de <c>cac:Signature</c>.</param>
    /// <param name="algorithm"><c>SHA1</c> o <c>SHA256</c>.</param>
    /// <exception cref="ArgumentException">Si el certificado no tiene clave privada RSA o el XML no tiene dónde poner la firma.</exception>
    /// <returns>El resultado de la operación.</returns>
    public static (byte[] Xml, string Hash) Sign(XDocument document, X509Certificate2 certificate, string idSignature, string algorithm = "SHA1")
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(certificate);
        ArgumentException.ThrowIfNullOrWhiteSpace(idSignature);

        using var password = certificate.GetRSAPrivateKey()
            ?? throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message115, nameof(certificate));

        // XmlDocument conserva los espacios tal cual: la firma se calcula sobre el texto exacto que se enviará.
        var xml = new XmlDocument { PreserveWhitespace = true };
        xml.LoadXml(document.ToString(SaveOptions.DisableFormatting));

        var container = xml.GetElementsByTagName("ExtensionContent", NsExt).OfType<XmlElement>().FirstOrDefault()
            ?? throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message116, nameof(document));

        var (signatureMethod, methodSummary) = Algorithms(algorithm);

        var signature = new SignedXml(xml) { SigningKey = password };
        signature.Signature.Id = idSignature;
        signature.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
        signature.SignedInfo.SignatureMethod = signatureMethod;

        var reference = new Reference(string.Empty) { DigestMethod = methodSummary };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signature.AddReference(reference);

        var certificateData = new KeyInfo();
        certificateData.AddClause(new KeyInfoX509Data(certificate));
        signature.KeyInfo = certificateData;

        signature.ComputeSignature();
        container.AppendChild(xml.ImportNode(signature.GetXml(), deep: true));

        var hash = Convert.ToBase64String(reference.DigestValue ?? throw new CryptographicException(AppResponseMessages.TechnicalErrors.SignatureDigestUnavailable));

        return (Save(xml), hash);
    }

    /// <summary>
    /// Comprueba que el XML fue firmado con el certificado esperado y que no se alteró después. La firma se verifica con
    /// la llave pública de <paramref name="certificate"/>, no con la que viene dentro del XML: si no, cualquiera podría
    /// firmar con su propio certificado. No valida la cadena de confianza del certificado.
    /// </summary>
    /// <param name="content">XML firmado.</param>
    /// <param name="certificate">Certificado con el que se espera que esté firmado (basta su parte pública).</param>
    /// <returns><c>true</c> si la firma es de ese certificado y el contenido no cambió.</returns>
    public static bool IsValidSignature(byte[] content, X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        ArgumentNullException.ThrowIfNull(content);

        var xml = new XmlDocument { PreserveWhitespace = true };
        using (var reader = XmlReader.Create(new MemoryStream(content), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            xml.Load(reader);
        }

        var node = xml.GetElementsByTagName("Signature", NsDs).OfType<XmlElement>().FirstOrDefault();
        if (node is null)
        {
            return false;
        }

        var signature = new SignedXml(xml);
        signature.LoadXml(node);

        return signature.CheckSignature(certificate, verifySignatureOnly: true);
    }

    /// <summary>Valor de <c>ds:DigestValue</c> de un XML firmado (el hash del comprobante), o <c>null</c>.</summary>
    /// <param name="content">Valor de entrada 'content'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string ReadHash(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var document = XDocument.Load(new MemoryStream(content));

        return document.Descendants(XName.Get("DigestValue", NsDs)).FirstOrDefault()?.Value;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="algorithm">Valor de entrada 'algorithm'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (string Signature, string Summary) Algorithms(string algorithm)
    {
        return algorithm.Trim().ToUpperInvariant() switch
        {
            "SHA1" => (SignedXml.XmlDsigRSASHA1Url, SignedXml.XmlDsigSHA1Url),
            "SHA256" => (SignedXml.XmlDsigRSASHA256Url, SignedXml.XmlDsigSHA256Url),
            _ => throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message018, (object)(algorithm)), nameof(algorithm))
        };
    }

    /// <summary>
    /// Serializa el documento firmado sin sangrías (no se debe tocar nada después de firmar).
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static byte[] Save(XmlDocument xml)
    {
        using var memory = new MemoryStream();
        using (var writer = XmlWriter.Create(memory, new XmlWriterSettings { Encoding = Utf8WithoutBom, Indent = false }))
        {
            xml.Save(writer);
        }

        return memory.ToArray();
    }
}