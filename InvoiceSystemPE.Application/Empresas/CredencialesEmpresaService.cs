using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
namespace InvoiceSystemPE.Application.Empresas;

public interface ICredencialesEmpresaService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa datos, CancellationToken ct = default);
}
public sealed class CredencialesEmpresaService(IRepositorioCredencialesEmpresa credenciales, IAlmacenSecretos secretos, IRegistroAuditoria auditoria, TimeProvider reloj) : ICredencialesEmpresaService
{
    /// <summary>Tamaño máximo del .pfx: un certificado digital real pesa unos pocos KB.</summary>
    public const int BytesMaximosCertificado = 100 * 1024;

    /// <summary>Largo máximo del certificado en Base64 (4 caracteres por cada 3 bytes).</summary>
    public const int CaracteresMaximosCertificado = (BytesMaximosCertificado + 2) / 3 * 4;

    /// <summary>Tamaño máximo de la solicitud que trae el certificado (Base64 en JSON más las credenciales).</summary>
    public const int BytesMaximosSolicitud = 256 * 1024;

    /// <summary>Campo de validación del certificado digital.</summary>
    private const string CampoCertificado = "certificado";

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default)
    {
        var c = await credenciales.ObtenerAsync(empresaId, ct);

        var configurada = c is not null && !string.IsNullOrWhiteSpace(c.UsuarioSol) && !string.IsNullOrWhiteSpace(c.SecretoClaveSol)
            && !string.IsNullOrWhiteSpace(c.SecretoCertificado) && c.CertificadoVence is not null;

        return ApiResponse<CredencialEmpresaDetalle>.Ok(c is null ? new(null, null, null, false) : new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, configurada), AppResponseMessages.EndpointOperations.CredencialesEmpresaObtener, AppResponseCodes.Messages.EndpointOperations.CredencialesEmpresaObtener);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Credenciales y certificado de la empresa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa datos, CancellationToken ct = default)
    {
        if (datos is null || string.IsNullOrWhiteSpace(datos.UsuarioSol) || string.IsNullOrWhiteSpace(datos.ClaveSol) || string.IsNullOrWhiteSpace(datos.CertificadoBase64) || string.IsNullOrWhiteSpace(datos.ClaveCertificado))
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid("credenciales", AppResponseMessages.BusinessErrors.Validation038, AppResponseCodes.Messages.BusinessErrors.Validation038);
        }

        if (datos.CertificadoBase64.Length > CaracteresMaximosCertificado)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid("certificadoBase64", AppResponseMessages.BusinessErrors.Validation039, AppResponseCodes.Messages.BusinessErrors.Validation039);
        }

        if (datos.UsuarioSol.Trim().Length > 20)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid("usuarioSol", AppResponseMessages.BusinessErrors.Validation040, AppResponseCodes.Messages.BusinessErrors.Validation040);
        }

        X509Certificate2 cert;
        byte[] contenidoCertificado = null;

        try
        {
            contenidoCertificado = Convert.FromBase64String(datos.CertificadoBase64);
            if (contenidoCertificado.Length > BytesMaximosCertificado)
            {
                return ApiResponse<CredencialEmpresaDetalle>.Invalid("certificadoBase64", AppResponseMessages.BusinessErrors.Validation039, AppResponseCodes.Messages.BusinessErrors.Validation039);
            }

            cert = X509CertificateLoader.LoadPkcs12(contenidoCertificado, datos.ClaveCertificado, X509KeyStorageFlags.EphemeralKeySet);
            if (!cert.HasPrivateKey)
            {
                cert.Dispose();
                throw new CryptographicException();
            }
        }
        catch (Exception)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid(CampoCertificado, AppResponseMessages.BusinessErrors.Validation041, AppResponseCodes.Messages.BusinessErrors.Validation041);
        }
        finally
        {
            if (contenidoCertificado is not null)
            {
                CryptographicOperations.ZeroMemory(contenidoCertificado);
            }
        }

        using var certificadoValidado = cert;
        if (cert.Subject.Length > 200)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid(CampoCertificado, AppResponseMessages.BusinessErrors.Validation042, AppResponseCodes.Messages.BusinessErrors.Validation042);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (cert.NotBefore.ToUniversalTime() > ahora || cert.NotAfter.ToUniversalTime() <= ahora)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid(CampoCertificado, AppResponseMessages.BusinessErrors.Validation043, AppResponseCodes.Messages.BusinessErrors.Validation043);
        }

        using var claveRsa = cert.GetRSAPrivateKey();
        if (claveRsa is null)
        {
            return ApiResponse<CredencialEmpresaDetalle>.Invalid(CampoCertificado, AppResponseMessages.BusinessErrors.Validation044, AppResponseCodes.Messages.BusinessErrors.Validation044);
        }

        if (!await credenciales.EmpresaActivaAsync(empresaId, ct))
        {
            return ApiResponse<CredencialEmpresaDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        // Una versión nueva evita mezclar credenciales anteriores y nuevas durante el reemplazo.
        var baseNombre = $"isp-empresa-{empresaId}-sunat-{Guid.NewGuid():N}";
        await secretos.GuardarAsync(baseNombre + "-sol", datos.ClaveSol, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx", datos.CertificadoBase64, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx-clave", datos.ClaveCertificado, ct);

        var c = await credenciales.ObtenerAsync(empresaId, ct) ?? new EmpresaCredencial { EmpresaId = empresaId };
        var anteriores = NombresSecretos(c.SecretoClaveSol, c.SecretoCertificado);
        c.UsuarioSol = datos.UsuarioSol.Trim();
        c.SecretoClaveSol = baseNombre + "-sol";
        c.SecretoCertificado = baseNombre + "-pfx";
        c.CertificadoVence = cert.NotAfter.ToUniversalTime();
        c.CertificadoTitular = cert.Subject;
        if (c.Id == 0)
        {
            credenciales.Agregar(c);
        }

        if (!await credenciales.GuardarSiEmpresaActivaAsync(empresaId, ct))
        {
            await EliminarAsync(NombresSecretos(baseNombre + "-sol", baseNombre + "-pfx"), ct);
            return ApiResponse<CredencialEmpresaDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict015, AppResponseCodes.Messages.BusinessErrors.Conflict015);
        }

        // Ya nadie apunta a los secretos anteriores: se borran para no acumular credenciales viejas.
        await EliminarAsync(anteriores, ct);

        // Sin usuario SOL, claves ni certificado: solo el vencimiento, para saber cuándo se cambió.
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.CredencialesSunatGuardadas, empresaId, "EmpresaCredencial", null, new { c.CertificadoVence }, ct);
        return ApiResponse<CredencialEmpresaDetalle>.Ok(new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true), AppResponseMessages.EndpointOperations.CredencialesEmpresaGuardar, AppResponseCodes.Messages.EndpointOperations.CredencialesEmpresaGuardar);
    }

    /// <summary>Los nombres de los tres secretos de una credencial (los que estén definidos).</summary>
    /// <param name="claveSol">Nombre del secreto de la clave SOL.</param>
    /// <param name="certificado">Nombre del secreto del certificado.</param>
    /// <returns>Los nombres.</returns>
    private static List<string> NombresSecretos(string claveSol, string certificado)
    {
        var nombres = new List<string>();
        if (!string.IsNullOrWhiteSpace(claveSol))
        {
            nombres.Add(claveSol);
        }

        if (!string.IsNullOrWhiteSpace(certificado))
        {
            nombres.Add(certificado);
            nombres.Add(certificado + "-clave");
        }

        return nombres;
    }

    /// <summary>Elimina los secretos indicados.</summary>
    /// <param name="nombres">Nombres de los secretos.</param>
    /// <param name="ct">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    private async Task EliminarAsync(List<string> nombres, CancellationToken ct)
    {
        foreach (var nombre in nombres)
        {
            await secretos.EliminarAsync(nombre, ct);
        }
    }
}