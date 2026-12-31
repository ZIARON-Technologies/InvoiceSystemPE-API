using InvoiceSystemPE.Sunat;
using InvoiceSystemPE.Sunat.Signing;
using InvoiceSystemPE.Sunat.Ubl;
using InvoiceSystemPE.UnitTests.Xml;
using Microsoft.Extensions.Options;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Submission;

/// <summary>
/// Pruebas de xml signer.
/// </summary>
[TestFixture]
public class XmlSignerTests
{

    /// <summary>
    /// Almacena el estado asociado a Ds.
    /// </summary>
    private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>
    /// Almacena el estado asociado a Ext.
    /// </summary>
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_signature_is_valid_and_goes_where_the_asks_sunat()
    {
        using var certificate = TestData.Certificate();
        var (xml, hash) = XmlSigner.Sign(InvoiceXmlBuilder.Generate(TestData.Invoice(), TestData.Company()), certificate, "SignatureSP");

        var document = XDocument.Load(new MemoryStream(xml));
        var signature = document.Descendants(Ds + "Signature").Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(XmlSigner.IsValidSignature(xml, certificate), Is.True);
            Assert.That(signature.Parent.Name, Is.EqualTo(Ext + "ExtensionContent"));
            Assert.That(signature.Attribute("Id")?.Value, Is.EqualTo("SignatureSP"), "ERR-2085: ds:Signature debe tener Id.");
            Assert.That(signature.Descendants(Ds + "CanonicalizationMethod").Single().Attribute("Algorithm").Value,
                Is.EqualTo("http://www.w3.org/TR/2001/REC-xml-c14n-20010315"));
            Assert.That(signature.Descendants(Ds + "SignatureMethod").Single().Attribute("Algorithm").Value,
                Is.EqualTo("http://www.w3.org/2000/09/xmldsig#rsa-sha1"));
            Assert.That(signature.Descendants(Ds + "Reference").Single().Attribute("URI").Value, Is.Empty);
            Assert.That(signature.Descendants(Ds + "X509Certificate").Single().Value, Is.Not.Empty);
            Assert.That(hash, Is.EqualTo(signature.Descendants(Ds + "DigestValue").Single().Value));
            Assert.That(XmlSigner.ReadHash(xml), Is.EqualTo(hash));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_xml_signed_follows_meeting_the_schema_official()
    {
        using var certificate = TestData.Certificate();
        var (xml, _) = XmlSigner.Sign(InvoiceXmlBuilder.Generate(TestData.Invoice(), TestData.Company()), certificate, "SignatureSP");

        Assert.That(SunatSchemas.ValidateInvoice(XDocument.Load(new MemoryStream(xml))), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_result_is_the_same_to_sign_of_new_and_the_hash_not_depends_of_certificate()
    {
        using var certificate = TestData.Certificate();
        using var other = TestData.Certificate();
        var invoice = TestData.Invoice();
        var company = TestData.Company();

        var first = XmlSigner.Sign(InvoiceXmlBuilder.Generate(invoice, company), certificate, "SignatureSP");
        var second = XmlSigner.Sign(InvoiceXmlBuilder.Generate(invoice, company), certificate, "SignatureSP");
        var withOther = XmlSigner.Sign(InvoiceXmlBuilder.Generate(invoice, company), other, "SignatureSP");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second.Xml, Is.EqualTo(first.Xml), "Se puede regenerar el XML si se pierde el archivo.");
            Assert.That(withOther.Hash, Is.EqualTo(first.Hash));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void If_alters_the_xml_the_signature_leaves_of_be_valid()
    {
        using var certificate = TestData.Certificate();
        var (xml, _) = XmlSigner.Sign(InvoiceXmlBuilder.Generate(TestData.Invoice(), TestData.Company()), certificate, "SignatureSP");

        var altered = System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(xml).Replace(">118.00<", ">1.00<", StringComparison.Ordinal));

        Assert.That(XmlSigner.IsValidSignature(altered, certificate), Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Can_sign_with_sha_256()
    {
        using var certificate = TestData.Certificate();
        var (xml, _) = XmlSigner.Sign(InvoiceXmlBuilder.Generate(TestData.Invoice(), TestData.Company()), certificate, "SignatureSP", "sha256");

        var method = XDocument.Load(new MemoryStream(xml)).Descendants(Ds + "SignatureMethod").Single().Attribute("Algorithm").Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(method, Is.EqualTo("http://www.w3.org/2001/04/xmldsig-more#rsa-sha256"));
            Assert.That(XmlSigner.IsValidSignature(xml, certificate), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rejects_a_certificate_without_password_private_and_a_algorithm_unknown()
    {
        using var certificate = TestData.Certificate();
        using var publicOnly = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificate(certificate.RawData);
        var xml = InvoiceXmlBuilder.Generate(TestData.Invoice(), TestData.Company());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => XmlSigner.Sign(xml, publicOnly, "SignatureSP"), Throws.ArgumentException.With.Message.Contains("clave privada"));
            Assert.That(() => XmlSigner.Sign(xml, certificate, "SignatureSP", "MD5"), Throws.ArgumentException);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_generator_returns_the_name_of_file_of_sunat()
    {
        using var certificate = TestData.Certificate();
        var generator = new XmlGenerator(Options.Create(new SunatOptions { SignatureAlgorithm = "SHA256" }));

        var document = generator.GenerateSigned(TestData.Invoice(), TestData.Company(), certificate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(document.FileName, Is.EqualTo("20123456789-01-F001-1"));
            Assert.That(document.Hash, Is.Not.Empty);
            Assert.That(document.Xml.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "Sin BOM.");
        }
    }
}