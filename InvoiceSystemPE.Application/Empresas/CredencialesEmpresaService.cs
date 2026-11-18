using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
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
public sealed class CredencialesEmpresaService(IRepositorioCredencialesEmpresa credenciales, IAlmacenSecretos secretos) : ICredencialesEmpresaService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default)
    {
        var c = await credenciales.ObtenerAsync(empresaId, ct);

        return Resultado<CredencialEmpresaDetalle>.Ok(c is null ? new(null, null, null, false) : new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="d">Valor de entrada 'd'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa d, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(d.UsuarioSol) || string.IsNullOrWhiteSpace(d.ClaveSol) || string.IsNullOrWhiteSpace(d.CertificadoBase64) || string.IsNullOrWhiteSpace(d.ClaveCertificado))
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido("credenciales", "Completa usuario SOL, clave SOL, certificado y contraseña.");
        }

        X509Certificate2 cert;

        try
        {
            cert = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(d.CertificadoBase64), d.ClaveCertificado, X509KeyStorageFlags.EphemeralKeySet);
            if (!cert.HasPrivateKey)
            {
                throw new CryptographicException();
            }
        }
        catch (Exception)
        {
            return Resultado<CredencialEmpresaDetalle>.Invalido("certificado", "El certificado .pfx o su contraseña no son válidos.");
        }

        var baseNombre = $"isp-empresa-{empresaId}-sunat";
        await secretos.GuardarAsync(baseNombre + "-sol", d.ClaveSol, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx", d.CertificadoBase64, ct);
        await secretos.GuardarAsync(baseNombre + "-pfx-clave", d.ClaveCertificado, ct);

        var c = await credenciales.ObtenerAsync(empresaId, ct) ?? new EmpresaCredencial { EmpresaId = empresaId };
        c.UsuarioSol = d.UsuarioSol.Trim();
        c.SecretoClaveSol = baseNombre + "-sol";
        c.SecretoCertificado = baseNombre + "-pfx";
        c.CertificadoVence = cert.NotAfter.ToUniversalTime();
        c.CertificadoTitular = cert.Subject;
        if (c.Id == 0)
        {
            credenciales.Agregar(c);
        }

        await credenciales.GuardarCambiosAsync(ct);

        return Resultado<CredencialEmpresaDetalle>.Ok(new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true));
    }
}