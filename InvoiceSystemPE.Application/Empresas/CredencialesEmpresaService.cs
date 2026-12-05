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
    Task<Resultado<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa datos, CancellationToken ct = default);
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
    public async Task<Resultado<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default)
    {
        var c = await credenciales.ObtenerAsync(empresaId, ct);

        var configurada = c is not null && !string.IsNullOrWhiteSpace(c.UsuarioSol) && !string.IsNullOrWhiteSpace(c.SecretoClaveSol)
            && !string.IsNullOrWhiteSpace(c.SecretoCertificado) && c.CertificadoVence is not null;

        return Resultado<CredencialEmpresaDetalle>.Ok(c is null ? new(null, null, null, false) : new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, configurada));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Credenciales y certificado de la empresa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa datos, CancellationToken ct = default)
    {
        if (datos is null || string.IsNullOrWhiteSpace(datos.UsuarioSol) || string.IsNullOrWhiteSpace(datos.ClaveSol) || string.IsNullOrWhiteSpace(datos.CertificadoBase64) || string.IsNullOrWhiteSpace(datos.ClaveCertificado))
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido("credenciales", "Completa usuario SOL, clave SOL, certificado y contraseña.");
        }

        if (datos.CertificadoBase64.Length > CaracteresMaximosCertificado)
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido("certificadoBase64", "El certificado pesa más de 100 KB. Revisa que sea el archivo .pfx de tu certificado digital.");
        }

        if (datos.UsuarioSol.Trim().Length > 20)
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido("usuarioSol", "El usuario SOL debe tener como máximo 20 caracteres.");
        }

        X509Certificate2 cert;
        byte[] contenidoCertificado = null;

        try
        {
            contenidoCertificado = Convert.FromBase64String(datos.CertificadoBase64);
            if (contenidoCertificado.Length > BytesMaximosCertificado)
            {
                return Resultado<CredencialEmpresaDetalle>.Invalido("certificadoBase64", "El certificado pesa más de 100 KB. Revisa que sea el archivo .pfx de tu certificado digital.");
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
            return Resultado<CredencialEmpresaDetalle>.Invalido(CampoCertificado, "El certificado .pfx o su contraseña no son válidos.");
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
            return Resultado<CredencialEmpresaDetalle>.Invalido(CampoCertificado, "El nombre del titular del certificado es demasiado largo para registrarlo.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (cert.NotBefore.ToUniversalTime() > ahora || cert.NotAfter.ToUniversalTime() <= ahora)
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido(CampoCertificado, "El certificado digital todavía no está vigente o ya venció.");
        }

        using var claveRsa = cert.GetRSAPrivateKey();
        if (claveRsa is null)
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido(CampoCertificado, "El certificado debe contener una clave privada RSA para firmar los documentos.");
        }

        if (!await credenciales.EmpresaActivaAsync(empresaId, ct))
        {
            return Resultado<CredencialEmpresaDetalle>.NoEncontrado("No encontramos la empresa activa.");
        }

        // Una versión nueva evita mezclar credenciales anteriores y nuevas durante el reemplazo.
        var baseNombre = $"isp-empresa-{empresaId}-sunat-{Guid.NewGuid():N}";
        await secretos.GuardarAsync(baseNombre + "-sol", datos.ClaveSol, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx", datos.CertificadoBase64, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx-clave", datos.ClaveCertificado, ct);

        var c = await credenciales.ObtenerAsync(empresaId, ct) ?? new EmpresaCredencial { EmpresaId = empresaId };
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
            return Resultado<CredencialEmpresaDetalle>.Conflicto("La empresa dejó de estar activa durante el registro de credenciales.");
        }

        // Sin usuario SOL, claves ni certificado: solo el vencimiento, para saber cuándo se cambió.
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.CredencialesSunatGuardadas, empresaId, "EmpresaCredencial", null, new { c.CertificadoVence }, ct);
        return Resultado<CredencialEmpresaDetalle>.Ok(new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true));
    }
}