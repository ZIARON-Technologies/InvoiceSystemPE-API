using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Credenciales SUNAT de cada empresa.
/// <list type="bullet">
/// <item><b>Las de la empresa:</b> el usuario SOL de <see cref="CompanyCredential"/> y los secretos cuyos nombres
/// guarda en <see cref="ISecretStore"/>: <c>SolPasswordSecret</c> (la clave SOL), <c>CertificateSecret</c> (el .pfx
/// en Base64) y <c>CertificateSecret + "-password"</c> (su contraseña). Se registran en la pantalla "Certificado digital".
/// En producción u OSE son obligatorias; en beta se usan si la empresa las registró (con el usuario MODDATOS de beta y
/// un certificado de prueba), igual que lo hará en producción.</item>
/// <item><b>Respaldo en beta:</b> si la empresa no registró las suyas, el usuario y la clave de prueba de la
/// configuración (<see cref="BetaCredentialOptions"/>) y el certificado de prueba configurado o, si no hay, uno
/// autofirmado por empresa.</item>
/// </list>
/// Los certificados beta se guardan temporalmente en memoria; los productivos se leen del almacén en cada operación.
/// </summary>
public sealed class SunatCredentialProvider(
    AppDbContext db,
    ISecretStore secrets,
    IOptions<BetaCredentialOptions> beta,
    IMemoryCache cache,
    ILogger<SunatCredentialProvider> logger,
    TimeProvider clock) : ISunatCredentials
{
    /// <summary>
    /// Sufijo del secreto con la contraseña del certificado.
    /// </summary>
    public const string CertificateSecretSuffix = "-password";

    /// <summary>
    /// Almacena el estado asociado a CacheDuration.
    /// </summary>
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Credenciales para el ambiente de la empresa. En beta se usan las de prueba de SUNAT (usuario <c>MODDATOS</c>)
    /// y un certificado de prueba. Devuelve <c>null</c> si la empresa todavía no las tiene configuradas.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<SunatCredentials> GetAsync(Company company, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(company);

        var ownItems = await CompanyCredentialsAsync(company, cancellationToken);
        if (ownItems is not null || company.Environment != SunatEnvironment.Beta || company.SubmissionMode != SubmissionMode.Sunat)
        {
            return ownItems;
        }

        if (string.IsNullOrWhiteSpace(beta.Value.SolUser) || string.IsNullOrWhiteSpace(beta.Value.SolPassword))
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message025);
            return null;
        }

        return new SunatCredentials(beta.Value.SolUser, beta.Value.SolPassword, BetaCertificate(company));
    }

    /// <summary>
    /// Las credenciales que la empresa registró, o <c>null</c> si no están completas o el certificado no está vigente.
    /// </summary>
    /// <param name="company">Empresa que emite.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Las credenciales de la empresa o <c>null</c>.</returns>
    private async Task<SunatCredentials> CompanyCredentialsAsync(Company company, CancellationToken cancellationToken)
    {
        // La empresa ya viene filtrada por quien llama (empresa activa o Worker): se busca su credencial por Id.
        var credential = company.Credential ?? await db.CredentialCompanies.IgnoreQueryFilters()
            .AsNoTracking().FirstOrDefaultAsync(c => c.CompanyId == company.Id, cancellationToken);
        if (credential is null || credential.CompanyId != company.Id || string.IsNullOrWhiteSpace(credential.SolUser)
            || string.IsNullOrWhiteSpace(credential.SolPasswordSecret) || string.IsNullOrWhiteSpace(credential.CertificateSecret))
        {
            return null;
        }

        var solPassword = await secrets.GetAsync(credential.SolPasswordSecret, cancellationToken);
        var base64 = await secrets.GetAsync(credential.CertificateSecret, cancellationToken);
        if (string.IsNullOrWhiteSpace(solPassword) || string.IsNullOrWhiteSpace(base64))
        {
            return null;
        }

        var certificatePassword = await secrets.GetAsync(credential.CertificateSecret + CertificateSecretSuffix, cancellationToken);
        var certificate = Load(base64, certificatePassword, credential.CertificateSecret);
        var now = clock.GetUtcNow().UtcDateTime;
        using var rsaKey = certificate.GetRSAPrivateKey();
        if (certificate.NotBefore.ToUniversalTime() > now || certificate.NotAfter.ToUniversalTime() <= now || rsaKey is null)
        {
            certificate.Dispose();
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message026, company.Id);
            return null;
        }

        return new SunatCredentials(credential.SolUser, solPassword, certificate, ReleaseCertificate: true);
    }

    /// <summary>
    /// El certificado de prueba configurado o, si no hay, uno autofirmado para la empresa.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private X509Certificate2 BetaCertificate(Company company)
    {
        return !string.IsNullOrWhiteSpace(beta.Value.Certificate)
            ? cache.GetOrCreate("sunat:beta:certificate", input =>
            {
                input.AbsoluteExpirationRelativeToNow = CacheDuration;
                return Load(beta.Value.Certificate, beta.Value.CertificatePassword, "Sunat:Beta:Certificate");
            })
            : cache.GetOrCreate($"sunat:beta:autofirmado:{company.Ruc}", input =>
        {
            input.AbsoluteExpirationRelativeToNow = CacheDuration;
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message027, company.Ruc);
            }
            return TestCertificate.Create(company.Ruc, company.LegalName);
        });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="base64">Valor de entrada 'base64'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="source">Valor de entrada 'source'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static X509Certificate2 Load(string base64, string password, string source)
    {
        try
        {
            var certificate = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(base64), password, X509KeyStorageFlags.EphemeralKeySet);
            if (!certificate.HasPrivateKey)
            {
                throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message012, (object)(source)));
            }

            return certificate;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message013, (object)(source)), ex);
        }
    }
}