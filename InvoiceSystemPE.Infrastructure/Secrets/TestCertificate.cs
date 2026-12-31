using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Certificado autofirmado para firmar en el ambiente beta de SUNAT y en las pruebas. NO sirve para producción: allí
/// el certificado lo emite una entidad acreditada y se registra en SUNAT.
/// </summary>
public static class TestCertificate
{
    /// <summary>
    /// Crea un certificado RSA de 2048 bits, válido por un año, con el RUC en la unidad organizativa (OU), como pide
    /// SUNAT para los certificados de sus emisores.
    /// </summary>
    /// <param name="ruc">RUC de la empresa.</param>
    /// <param name="legalName">Razón social (va en el nombre común).</param>
    /// <returns>El resultado de la operación.</returns>
    public static X509Certificate2 Create(string ruc, string legalName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruc);

        var name = new X500DistinguishedNameBuilder();
        name.AddCountryOrRegion("PE");
        name.AddOrganizationName(string.IsNullOrWhiteSpace(legalName) ? ruc : legalName);
        name.AddOrganizationalUnitName(ruc);
        name.AddCommonName($"PRUEBA {ruc}");

        using var password = RSA.Create(2048);
        var request = new CertificateRequest(name.Build(), password, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, critical: true));

        var now = DateTimeOffset.UtcNow;
        using var temporary = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(1));

        // Se exporta y se vuelve a cargar para que la clave privada quede utilizable en Windows, Linux y macOS.
        return X509CertificateLoader.LoadPkcs12(temporary.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);
    }
}