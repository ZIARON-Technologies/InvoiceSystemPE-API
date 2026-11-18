using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Certificado autofirmado para firmar en el ambiente beta de SUNAT y en las pruebas. NO sirve para producción: allí
/// el certificado lo emite una entidad acreditada y se registra en SUNAT.
/// </summary>
public static class CertificadoPrueba
{
    /// <summary>
    /// Crea un certificado RSA de 2048 bits, válido por un año, con el RUC en la unidad organizativa (OU), como pide
    /// SUNAT para los certificados de sus emisores.
    /// </summary>
    /// <param name="ruc">RUC de la empresa.</param>
    /// <param name="razonSocial">Razón social (va en el nombre común).</param>
    /// <returns>El resultado de la operación.</returns>
    public static X509Certificate2 Crear(string ruc, string razonSocial)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruc);

        var nombre = new X500DistinguishedNameBuilder();
        nombre.AddCountryOrRegion("PE");
        nombre.AddOrganizationName(string.IsNullOrWhiteSpace(razonSocial) ? ruc : razonSocial);
        nombre.AddOrganizationalUnitName(ruc);
        nombre.AddCommonName($"PRUEBA {ruc}");

        using var clave = RSA.Create(2048);
        var solicitud = new CertificateRequest(nombre.Build(), clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        solicitud.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, critical: true));

        var ahora = DateTimeOffset.UtcNow;
        using var temporal = solicitud.CreateSelfSigned(ahora.AddDays(-1), ahora.AddYears(1));

        // Se exporta y se vuelve a cargar para que la clave privada quede utilizable en Windows, Linux y macOS.
        return X509CertificateLoader.LoadPkcs12(temporal.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);
    }
}