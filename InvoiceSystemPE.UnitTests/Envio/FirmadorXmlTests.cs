using InvoiceSystemPE.Sunat;
using InvoiceSystemPE.Sunat.Signing;
using InvoiceSystemPE.Sunat.Ubl;
using InvoiceSystemPE.UnitTests.Xml;
using Microsoft.Extensions.Options;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Envio;

[TestFixture]
public class FirmadorXmlTests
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
    public void La_firma_es_valida_y_va_donde_la_pide_SUNAT()
    {
        using var certificado = DatosPrueba.Certificado();
        var (xml, hash) = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(DatosPrueba.Factura(), DatosPrueba.Empresa()), certificado, "SignatureSP");

        var documento = XDocument.Load(new MemoryStream(xml));
        var firma = documento.Descendants(Ds + "Signature").Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(FirmadorXml.EsFirmaValida(xml, certificado), Is.True);
            Assert.That(firma.Parent.Name, Is.EqualTo(Ext + "ExtensionContent"));
            Assert.That(firma.Attribute("Id")?.Value, Is.EqualTo("SignatureSP"), "ERR-2085: ds:Signature debe tener Id.");
            Assert.That(firma.Descendants(Ds + "CanonicalizationMethod").Single().Attribute("Algorithm").Value,
                Is.EqualTo("http://www.w3.org/TR/2001/REC-xml-c14n-20010315"));
            Assert.That(firma.Descendants(Ds + "SignatureMethod").Single().Attribute("Algorithm").Value,
                Is.EqualTo("http://www.w3.org/2000/09/xmldsig#rsa-sha1"));
            Assert.That(firma.Descendants(Ds + "Reference").Single().Attribute("URI").Value, Is.Empty);
            Assert.That(firma.Descendants(Ds + "X509Certificate").Single().Value, Is.Not.Empty);
            Assert.That(hash, Is.EqualTo(firma.Descendants(Ds + "DigestValue").Single().Value));
            Assert.That(FirmadorXml.LeerHash(xml), Is.EqualTo(hash));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_XML_firmado_sigue_cumpliendo_el_esquema_oficial()
    {
        using var certificado = DatosPrueba.Certificado();
        var (xml, _) = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(DatosPrueba.Factura(), DatosPrueba.Empresa()), certificado, "SignatureSP");

        Assert.That(EsquemasSunat.ValidarFactura(XDocument.Load(new MemoryStream(xml))), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_resultado_es_el_mismo_al_firmar_de_nuevo_y_el_hash_no_depende_del_certificado()
    {
        using var certificado = DatosPrueba.Certificado();
        using var otro = DatosPrueba.Certificado();
        var factura = DatosPrueba.Factura();
        var empresa = DatosPrueba.Empresa();

        var primera = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(factura, empresa), certificado, "SignatureSP");
        var segunda = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(factura, empresa), certificado, "SignatureSP");
        var conOtro = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(factura, empresa), otro, "SignatureSP");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(segunda.Xml, Is.EqualTo(primera.Xml), "Se puede regenerar el XML si se pierde el archivo.");
            Assert.That(conOtro.Hash, Is.EqualTo(primera.Hash));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Si_se_altera_el_XML_la_firma_deja_de_ser_valida()
    {
        using var certificado = DatosPrueba.Certificado();
        var (xml, _) = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(DatosPrueba.Factura(), DatosPrueba.Empresa()), certificado, "SignatureSP");

        var alterado = System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(xml).Replace(">118.00<", ">1.00<", StringComparison.Ordinal));

        Assert.That(FirmadorXml.EsFirmaValida(alterado, certificado), Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Puede_firmar_con_SHA256()
    {
        using var certificado = DatosPrueba.Certificado();
        var (xml, _) = FirmadorXml.Firmar(FacturaBoletaXmlBuilder.Generar(DatosPrueba.Factura(), DatosPrueba.Empresa()), certificado, "SignatureSP", "sha256");

        var metodo = XDocument.Load(new MemoryStream(xml)).Descendants(Ds + "SignatureMethod").Single().Attribute("Algorithm").Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(metodo, Is.EqualTo("http://www.w3.org/2001/04/xmldsig-more#rsa-sha256"));
            Assert.That(FirmadorXml.EsFirmaValida(xml, certificado), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rechaza_un_certificado_sin_clave_privada_y_un_algoritmo_desconocido()
    {
        using var certificado = DatosPrueba.Certificado();
        using var soloPublico = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificate(certificado.RawData);
        var xml = FacturaBoletaXmlBuilder.Generar(DatosPrueba.Factura(), DatosPrueba.Empresa());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => FirmadorXml.Firmar(xml, soloPublico, "SignatureSP"), Throws.ArgumentException.With.Message.Contains("clave privada"));
            Assert.That(() => FirmadorXml.Firmar(xml, certificado, "SignatureSP", "MD5"), Throws.ArgumentException);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_generador_devuelve_el_nombre_de_archivo_de_SUNAT()
    {
        using var certificado = DatosPrueba.Certificado();
        var generador = new GeneradorXml(Options.Create(new OpcionesSunat { AlgoritmoFirma = "SHA256" }));

        var documento = generador.GenerarFirmado(DatosPrueba.Factura(), DatosPrueba.Empresa(), certificado);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(documento.NombreArchivo, Is.EqualTo("20123456789-01-F001-1"));
            Assert.That(documento.Hash, Is.Not.Empty);
            Assert.That(documento.Xml.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "Sin BOM.");
        }
    }
}