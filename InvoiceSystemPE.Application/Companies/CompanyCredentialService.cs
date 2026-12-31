using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Implementación de <see cref="ICompanyCredentialService"/>.
/// </summary>
public sealed class CompanyCredentialService(ICompanyCredentialRepository companyCredentialRepository, ISecretStore secrets, IAuditLog audit, TimeProvider clock) : ICompanyCredentialService
{
    /// <summary>Tamaño máximo del .pfx: un certificado digital real pesa unos pocos KB.</summary>
    public const int CertificateMaxBytes = 100 * 1024;

    /// <summary>Largo máximo del certificado en Base64 (4 caracteres por cada 3 bytes).</summary>
    public const int CertificateMaxCharacters = (CertificateMaxBytes + 2) / 3 * 4;

    /// <summary>Tamaño máximo de la solicitud que trae el certificado (Base64 en JSON más las credenciales).</summary>
    public const int RequestMaxBytes = 256 * 1024;

    /// <summary>Campo de validación del certificado digital.</summary>
    private const string CertificateField = "certificate";

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyCredentialDetail>> GetAsync(int companyId, CancellationToken ct = default)
    {
        var c = await companyCredentialRepository.GetAsync(companyId, ct);

        var configured = c is not null && !string.IsNullOrWhiteSpace(c.SolUser) && !string.IsNullOrWhiteSpace(c.SolPasswordSecret)
            && !string.IsNullOrWhiteSpace(c.CertificateSecret) && c.CertificateExpiresAt is not null;

        return ApiResponse<CompanyCredentialDetail>.Ok(c is null ? new(null, null, null, false) : new(c.SolUser, c.CertificateExpiresAt, c.HolderCertificate, configured), AppResponseMessages.EndpointOperations.CredentialsCompanyGet, AppResponseCodes.Messages.EndpointOperations.CredentialsCompanyGet);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Credenciales y certificado de la empresa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyCredentialDetail>> SaveAsync(int companyId, CompanyCredentialData data, CancellationToken ct = default)
    {
        if (data is null || string.IsNullOrWhiteSpace(data.SolUser) || string.IsNullOrWhiteSpace(data.SolPassword) || string.IsNullOrWhiteSpace(data.Base64Certificate) || string.IsNullOrWhiteSpace(data.CertificatePassword))
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid("credentials", AppResponseMessages.BusinessErrors.Validation038, AppResponseCodes.Messages.BusinessErrors.Validation038);
        }

        if (data.Base64Certificate.Length > CertificateMaxCharacters)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid("base64Certificate", AppResponseMessages.BusinessErrors.Validation039, AppResponseCodes.Messages.BusinessErrors.Validation039);
        }

        if (data.SolUser.Trim().Length > 20)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid("solUser", AppResponseMessages.BusinessErrors.Validation040, AppResponseCodes.Messages.BusinessErrors.Validation040);
        }

        X509Certificate2 cert;
        byte[] certificateContent = null;

        try
        {
            certificateContent = Convert.FromBase64String(data.Base64Certificate);
            if (certificateContent.Length > CertificateMaxBytes)
            {
                return ApiResponse<CompanyCredentialDetail>.Invalid("base64Certificate", AppResponseMessages.BusinessErrors.Validation039, AppResponseCodes.Messages.BusinessErrors.Validation039);
            }

            cert = X509CertificateLoader.LoadPkcs12(certificateContent, data.CertificatePassword, X509KeyStorageFlags.EphemeralKeySet);
            if (!cert.HasPrivateKey)
            {
                cert.Dispose();
                throw new CryptographicException();
            }
        }
        catch (Exception)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid(CertificateField, AppResponseMessages.BusinessErrors.Validation041, AppResponseCodes.Messages.BusinessErrors.Validation041);
        }
        finally
        {
            if (certificateContent is not null)
            {
                CryptographicOperations.ZeroMemory(certificateContent);
            }
        }

        using var validatedCertificate = cert;
        if (cert.Subject.Length > 200)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid(CertificateField, AppResponseMessages.BusinessErrors.Validation042, AppResponseCodes.Messages.BusinessErrors.Validation042);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (cert.NotBefore.ToUniversalTime() > now || cert.NotAfter.ToUniversalTime() <= now)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid(CertificateField, AppResponseMessages.BusinessErrors.Validation043, AppResponseCodes.Messages.BusinessErrors.Validation043);
        }

        using var rsaKey = cert.GetRSAPrivateKey();
        if (rsaKey is null)
        {
            return ApiResponse<CompanyCredentialDetail>.Invalid(CertificateField, AppResponseMessages.BusinessErrors.Validation044, AppResponseCodes.Messages.BusinessErrors.Validation044);
        }

        if (!await companyCredentialRepository.ActiveCompanyAsync(companyId, ct))
        {
            return ApiResponse<CompanyCredentialDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        // Una versión nueva evita mezclar credenciales anteriores y nuevas durante el reemplazo.
        var nameBase = $"isp-empresa-{companyId}-sunat-{Guid.NewGuid():N}";
        await secrets.SaveAsync(nameBase + "-sol", data.SolPassword, ct);
        await secrets.SaveAsync(nameBase + "-pfx", data.Base64Certificate, ct);
        await secrets.SaveAsync(nameBase + "-pfx-password", data.CertificatePassword, ct);

        var c = await companyCredentialRepository.GetAsync(companyId, ct) ?? new CompanyCredential { CompanyId = companyId };
        var previous = SecretNames(c.SolPasswordSecret, c.CertificateSecret);
        c.SolUser = data.SolUser.Trim();
        c.SolPasswordSecret = nameBase + "-sol";
        c.CertificateSecret = nameBase + "-pfx";
        c.CertificateExpiresAt = cert.NotAfter.ToUniversalTime();
        c.HolderCertificate = cert.Subject;
        if (c.Id == 0)
        {
            companyCredentialRepository.Add(c);
        }

        if (!await companyCredentialRepository.SaveActiveCompanyIfAsync(companyId, ct))
        {
            await DeleteAsync(SecretNames(nameBase + "-sol", nameBase + "-pfx"), ct);
            return ApiResponse<CompanyCredentialDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict015, AppResponseCodes.Messages.BusinessErrors.Conflict015);
        }

        // Ya nadie apunta a los secretos anteriores: se borran para no acumular credenciales viejas.
        await DeleteAsync(previous, ct);

        // Sin usuario SOL, claves ni certificado: solo el vencimiento, para saber cuándo se cambió.
        await audit.RegisterOperationAsync(AuditActions.SavedSunatCredentials, companyId, "CompanyCredential", null, new { c.CertificateExpiresAt }, ct);
        return ApiResponse<CompanyCredentialDetail>.Ok(new(c.SolUser, c.CertificateExpiresAt, c.HolderCertificate, true), AppResponseMessages.EndpointOperations.CredentialsCompanySave, AppResponseCodes.Messages.EndpointOperations.CredentialsCompanySave);
    }

    /// <summary>Los nombres de los tres secretos de una credencial (los que estén definidos).</summary>
    /// <param name="solPassword">Nombre del secreto de la clave SOL.</param>
    /// <param name="certificate">Nombre del secreto del certificado.</param>
    /// <returns>Los nombres.</returns>
    private static List<string> SecretNames(string solPassword, string certificate)
    {
        var names = new List<string>();
        if (!string.IsNullOrWhiteSpace(solPassword))
        {
            names.Add(solPassword);
        }

        if (!string.IsNullOrWhiteSpace(certificate))
        {
            names.Add(certificate);
            names.Add(certificate + "-password");
        }

        return names;
    }

    /// <summary>Elimina los secretos indicados.</summary>
    /// <param name="names">Nombres de los secretos.</param>
    /// <param name="ct">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    private async Task DeleteAsync(List<string> names, CancellationToken ct)
    {
        foreach (var name in names)
        {
            await secrets.DeleteAsync(name, ct);
        }
    }
}