using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.UnitTests.Envio;

/// <summary>
/// Empresa, comprobante, certificado y respuestas de SUNAT de ejemplo para las pruebas de la capa Sunat.
/// </summary>
internal static class DatosPrueba
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static Empresa Empresa()
    {
        return new()
        {
            Ruc = "20123456789",
            RazonSocial = "EMPRESA DE PRUEBA S.A.C.",
            Direccion = "AV. LOS OLIVOS 123",
            Departamento = "LIMA",
            Provincia = "LIMA",
            Distrito = "MIRAFLORES",
            Ubigeo = "150122"
        }
        ;
    }

    /// <summary>
    /// Factura F001-1 de S/ 118.00 (un ítem gravado).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static Comprobante Factura()
    {
        var comprobante = new Comprobante
        {
            TipoDocumento = TipoDocumento.Factura,
            Serie = "F001",
            Numero = 1,
            FechaEmision = new DateTime(2027, 1, 15, 10, 30, 0, DateTimeKind.Unspecified),
            ClienteTipoDocumento = TipoDocumentoIdentidad.Ruc,
            ClienteNumeroDocumento = "20987654321",
            ClienteNombre = "CLIENTE PRUEBA S.A."
        };
        ComprobanteCalculado.Aplicar(comprobante,
            [new LineaVenta(new ItemVenta(1, 118.00m, TipoAfectacionIgv.Gravado), "Producto de prueba")],
            new ParametrosCalculo(18m));

        return comprobante;
    }

    /// <summary>
    /// Certificado autofirmado con clave privada RSA, como el de beta.
    /// </summary>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static X509Certificate2 Certificado(string ruc = "20123456789")
    {
        using var clave = RSA.Create(2048);
        var solicitud = new CertificateRequest($"CN=PRUEBA {ruc}, OU={ruc}, O=PRUEBA, C=PE", clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var temporal = solicitud.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));

        return X509CertificateLoader.LoadPkcs12(temporal.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);
    }

    /// <summary>
    /// CDR (ApplicationResponse) como el que devuelve SUNAT, con el código y las notas indicadas.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="descripcion">Valor de entrada 'descripcion'.</param>
    /// <param name="notas">Valor de entrada 'notas'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Cdr(int codigo, string descripcion, params string[] notas)
    {
        return $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <ar:ApplicationResponse xmlns:ar="urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2"
            xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
          <cbc:UBLVersionID>2.0</cbc:UBLVersionID>
          <cbc:ID>171234567890</cbc:ID>
          <cbc:IssueDate>2027-01-15</cbc:IssueDate>
          {string.Concat(notas.Select(n => $"<cbc:Note>{n}</cbc:Note>"))}
          <cac:DocumentResponse>
            <cac:Response>
              <cbc:ReferenceID>F001-1</cbc:ReferenceID>
              <cbc:ResponseCode>{codigo}</cbc:ResponseCode>
              <cbc:Description>{descripcion}</cbc:Description>
            </cac:Response>
          </cac:DocumentResponse>
        </ar:ApplicationResponse>
        """;
    }

    /// <summary>ZIP con el CDR adentro, en Base64, como viene en <c>applicationResponse</c>.</summary>
    /// <param name="cdr">Valor de entrada 'cdr'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string CdrEnZip(string cdr)
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            // SUNAT incluye una carpeta vacía además del XML.
            zip.CreateEntry("dummy/");
            using var flujo = zip.CreateEntry("R-20123456789-01-F001-1.xml").Open();
            flujo.Write(Encoding.UTF8.GetBytes(cdr));
        }

        return Convert.ToBase64String(memoria.ToArray());
    }

    /// <summary>Respuesta SOAP correcta de <c>sendBill</c>.</summary>
    /// <param name="base64">Valor de entrada 'base64'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string RespuestaSendBill(string base64)
    {
        return $"""
        <soap-env:Envelope xmlns:soap-env="http://schemas.xmlsoap.org/soap/envelope/">
          <soap-env:Header/>
          <soap-env:Body>
            <br:sendBillResponse xmlns:br="http://service.sunat.gob.pe"><applicationResponse>{base64}</applicationResponse></br:sendBillResponse>
          </soap-env:Body>
        </soap-env:Envelope>
        """;
    }

    /// <summary>
    /// Falla SOAP de SUNAT.
    /// </summary>
    /// <param name="faultcode">Valor de entrada 'faultcode'.</param>
    /// <param name="faultstring">Valor de entrada 'faultstring'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Falla(string faultcode, string faultstring)
    {
        return $"""
        <soap-env:Envelope xmlns:soap-env="http://schemas.xmlsoap.org/soap/envelope/">
          <soap-env:Body>
            <soap-env:Fault><faultcode>{faultcode}</faultcode><faultstring>{faultstring}</faultstring></soap-env:Fault>
          </soap-env:Body>
        </soap-env:Envelope>
        """;
    }
}