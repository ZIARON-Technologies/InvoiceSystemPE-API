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
/// <item><b>Las de la empresa:</b> el usuario SOL de <see cref="EmpresaCredencial"/> y los secretos cuyos nombres
/// guarda en <see cref="IAlmacenSecretos"/>: <c>SecretoClaveSol</c> (la clave SOL), <c>SecretoCertificado</c> (el .pfx
/// en Base64) y <c>SecretoCertificado + "-clave"</c> (su contraseña). Se registran en la pantalla "Certificado digital".
/// En producción u OSE son obligatorias; en beta se usan si la empresa las registró (con el usuario MODDATOS de beta y
/// un certificado de prueba), igual que lo hará en producción.</item>
/// <item><b>Respaldo en beta:</b> si la empresa no registró las suyas, el usuario y la clave de prueba de la
/// configuración (<see cref="OpcionesCredencialesBeta"/>) y el certificado de prueba configurado o, si no hay, uno
/// autofirmado por empresa.</item>
/// </list>
/// Los certificados beta se guardan temporalmente en memoria; los productivos se leen del almacén en cada operación.
/// </summary>
public sealed class CredencialesSunatProvider(
    AppDbContext db,
    IAlmacenSecretos secretos,
    IOptions<OpcionesCredencialesBeta> beta,
    IMemoryCache cache,
    ILogger<CredencialesSunatProvider> logger,
    TimeProvider reloj) : ICredencialesSunat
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

        var propias = await CredencialesDeLaEmpresaAsync(empresa, cancellationToken);
        if (propias is not null || empresa.Ambiente != AmbienteSunat.Beta || empresa.ModoEnvio != ModoEnvio.Sunat)
        {
            return propias;
        }

        if (string.IsNullOrWhiteSpace(beta.Value.UsuarioSol) || string.IsNullOrWhiteSpace(beta.Value.ClaveSol))
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message025);
            return null;
        }

        return new CredencialesSunat(beta.Value.UsuarioSol, beta.Value.ClaveSol, CertificadoBeta(empresa));
    }

    /// <summary>
    /// Las credenciales que la empresa registró, o <c>null</c> si no están completas o el certificado no está vigente.
    /// </summary>
    /// <param name="empresa">Empresa que emite.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Las credenciales de la empresa o <c>null</c>.</returns>
    private async Task<CredencialesSunat> CredencialesDeLaEmpresaAsync(Empresa empresa, CancellationToken cancellationToken)
    {
        // La empresa ya viene filtrada por quien llama (empresa activa o Worker): se busca su credencial por Id.
        var credencial = empresa.Credencial ?? await db.EmpresasCredenciales.IgnoreQueryFilters()
            .AsNoTracking().FirstOrDefaultAsync(c => c.EmpresaId == empresa.Id, cancellationToken);
        if (credencial is null || credencial.EmpresaId != empresa.Id || string.IsNullOrWhiteSpace(credencial.UsuarioSol)
            || string.IsNullOrWhiteSpace(credencial.SecretoClaveSol) || string.IsNullOrWhiteSpace(credencial.SecretoCertificado))
        {
            return null;
        }

        var claveSol = await secretos.ObtenerAsync(credencial.SecretoClaveSol, cancellationToken);
        var base64 = await secretos.ObtenerAsync(credencial.SecretoCertificado, cancellationToken);
        if (string.IsNullOrWhiteSpace(claveSol) || string.IsNullOrWhiteSpace(base64))
        {
            return null;
        }

        var claveCertificado = await secretos.ObtenerAsync(credencial.SecretoCertificado + SufijoClaveCertificado, cancellationToken);
        var certificado = Cargar(base64, claveCertificado, credencial.SecretoCertificado);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        using var claveRsa = certificado.GetRSAPrivateKey();
        if (certificado.NotBefore.ToUniversalTime() > ahora || certificado.NotAfter.ToUniversalTime() <= ahora || claveRsa is null)
        {
            certificado.Dispose();
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message026, empresa.Id);
            return null;
        }

        return new CredencialesSunat(credencial.UsuarioSol, claveSol, certificado, LiberarCertificado: true);
    }

    /// <summary>
    /// El certificado de prueba configurado o, si no hay, uno autofirmado para la empresa.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private X509Certificate2 CertificadoBeta(Empresa empresa)
    {
        return !string.IsNullOrWhiteSpace(beta.Value.Certificado)
            ? cache.GetOrCreate("sunat:beta:certificado", entrada =>
            {
                entrada.AbsoluteExpirationRelativeToNow = DuracionCache;
                return Cargar(beta.Value.Certificado, beta.Value.ClaveCertificado, "Sunat:Beta:Certificado");
            })
            : cache.GetOrCreate($"sunat:beta:autofirmado:{empresa.Ruc}", entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = DuracionCache;
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message027, empresa.Ruc);
            }
            return CertificadoPrueba.Crear(empresa.Ruc, empresa.RazonSocial);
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
            var certificado = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(base64), clave, X509KeyStorageFlags.EphemeralKeySet);
            if (!certificado.HasPrivateKey)
            {
                throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message012, (object)(origen)));
            }

            return certificado;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message013, (object)(origen)), ex);
        }
    }
}