using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Credenciales SUNAT de cada empresa.
/// <list type="bullet">
/// <item><b>Beta:</b> usuario y clave de prueba (<see cref="OpcionesCredencialesBeta"/>) y el certificado de prueba
/// configurado o, si no hay, uno autofirmado por empresa.</item>
/// <item><b>Producción u OSE:</b> el usuario SOL de <see cref="EmpresaCredencial"/> y los secretos cuyos nombres guarda:
/// <c>SecretoClaveSol</c> (la clave SOL), <c>SecretoCertificado</c> (el .pfx en Base64) y
/// <c>SecretoCertificado + "-clave"</c> (su contraseña). Se leen de la configuración: user-secrets en local y Key
/// Vault en Azure (Etapa 4, con el proveedor de configuración de Key Vault).</item>
/// </list>
/// Los certificados se guardan en memoria 30 minutos para no leerlos en cada envío.
/// </summary>
public sealed class CredencialesSunatProvider(
    AppDbContext db,
    IConfiguration configuration,
    IOptions<OpcionesCredencialesBeta> beta,
    IMemoryCache cache,
    ILogger<CredencialesSunatProvider> logger) : ICredencialesSunat
{
    /// <summary>
    /// Sufijo del secreto con la contraseña del certificado.
    /// </summary>
    public const string SufijoClaveCertificado = "-clave";

    /// <summary>
    /// Almacena el estado asociado a DuracionCache.
    /// </summary>
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(30);

    /// <inheritdoc />
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CredencialesSunat> ObtenerAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(empresa);

        if (empresa.Ambiente == AmbienteSunat.Beta && empresa.ModoEnvio == ModoEnvio.Sunat)
        {
            if (string.IsNullOrWhiteSpace(beta.Value.UsuarioSol) || string.IsNullOrWhiteSpace(beta.Value.ClaveSol))
            {
                logger.LogWarning("No se configuraron las credenciales SUNAT beta en el proveedor seguro de configuración.");
                return null;
            }

            return new CredencialesSunat(beta.Value.UsuarioSol, beta.Value.ClaveSol, CertificadoBeta(empresa));
        }

        // La empresa ya viene filtrada por quien llama (empresa activa o Worker): se busca su credencial por Id.
        var credencial = empresa.Credencial ?? await db.EmpresasCredenciales.IgnoreQueryFilters()
            .AsNoTracking().FirstOrDefaultAsync(c => c.EmpresaId == empresa.Id, cancellationToken);
        if (credencial is null || string.IsNullOrWhiteSpace(credencial.UsuarioSol)
            || string.IsNullOrWhiteSpace(credencial.SecretoClaveSol) || string.IsNullOrWhiteSpace(credencial.SecretoCertificado))
        {
            return null;
        }

        var claveSol = configuration[credencial.SecretoClaveSol];
        var certificado = CertificadoDeSecreto(credencial.SecretoCertificado);

        return string.IsNullOrEmpty(claveSol) || certificado is null ? null : new CredencialesSunat(credencial.UsuarioSol, claveSol, certificado);
    }

    /// <summary>
    /// El certificado de prueba configurado o, si no hay, uno autofirmado para la empresa.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private X509Certificate2 CertificadoBeta(Empresa empresa)
    {
        if (!string.IsNullOrWhiteSpace(beta.Value.Certificado))
        {
            return cache.GetOrCreate("sunat:beta:certificado", entrada =>
            {
                entrada.AbsoluteExpirationRelativeToNow = DuracionCache;
                return Cargar(beta.Value.Certificado, beta.Value.ClaveCertificado, "Sunat:Beta:Certificado");
            })!;
        }

        return cache.GetOrCreate($"sunat:beta:autofirmado:{empresa.Ruc}", entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = DuracionCache;
            logger.LogInformation("Se usa un certificado autofirmado para firmar en beta los comprobantes del RUC {Ruc}.", empresa.Ruc);
            return CertificadoPrueba.Crear(empresa.Ruc, empresa.RazonSocial);
        })!;
    }

    /// <summary>Lee el .pfx (Base64) y su contraseña de la configuración; <c>null</c> si falta el secreto.</summary>
    /// <param name="nombreSecreto">Valor de entrada 'nombreSecreto'.</param>
    /// <returns>El resultado de la operación.</returns>
    private X509Certificate2 CertificadoDeSecreto(string nombreSecreto)
    {
        return cache.GetOrCreate($"sunat:certificado:{nombreSecreto}", entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = DuracionCache;
            var base64 = configuration[nombreSecreto];
            return string.IsNullOrWhiteSpace(base64) ? null : Cargar(base64, configuration[nombreSecreto + SufijoClaveCertificado], nombreSecreto);
        });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="base64">Valor de entrada 'base64'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="origen">Valor de entrada 'origen'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static X509Certificate2 Cargar(string base64, string clave, string origen)
    {
        try
        {
            var certificado = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(base64), clave, X509KeyStorageFlags.Exportable);
            if (!certificado.HasPrivateKey)
            {
                throw new InvalidOperationException($"El certificado de '{origen}' no trae la clave privada.");
            }

            return certificado;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException($"No se pudo leer el certificado de '{origen}': revisa que sea un .pfx en Base64 y su contraseña.", ex);
        }
    }
}