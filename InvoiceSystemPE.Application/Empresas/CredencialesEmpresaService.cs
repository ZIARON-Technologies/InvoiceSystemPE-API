using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
namespace InvoiceSystemPE.Application.Empresas;

public sealed record CredencialEmpresaDetalle(string UsuarioSol, DateTime? CertificadoVence, string CertificadoTitular, bool Configurada);
public sealed record DatosCredencialEmpresa(string UsuarioSol, string ClaveSol, string CertificadoBase64, string ClaveCertificado);
public interface ICredencialesEmpresaService { Task<Resultado<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default); Task<Resultado<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa datos, CancellationToken ct = default); }
public sealed class CredencialesEmpresaService(IRepositorioCredencialesEmpresa credenciales, IAlmacenSecretos secretos) : ICredencialesEmpresaService
{
    public async Task<Resultado<CredencialEmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken ct = default) { var c = await credenciales.ObtenerAsync(empresaId, ct); return Resultado<CredencialEmpresaDetalle>.Ok(c is null ? new(null, null, null, false) : new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true)); }
    public async Task<Resultado<CredencialEmpresaDetalle>> GuardarAsync(int empresaId, DatosCredencialEmpresa d, CancellationToken ct = default) { if (string.IsNullOrWhiteSpace(d.UsuarioSol) || string.IsNullOrWhiteSpace(d.ClaveSol) || string.IsNullOrWhiteSpace(d.CertificadoBase64) || string.IsNullOrWhiteSpace(d.ClaveCertificado)) return Resultado<CredencialEmpresaDetalle>.Invalido("credenciales", "Completa usuario SOL, clave SOL, certificado y contraseña."); X509Certificate2 cert; try { cert = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(d.CertificadoBase64), d.ClaveCertificado, X509KeyStorageFlags.EphemeralKeySet); if (!cert.HasPrivateKey) throw new CryptographicException(); } catch (Exception) { return Resultado<CredencialEmpresaDetalle>.Invalido("certificado", "El certificado .pfx o su contraseña no son válidos."); } var baseNombre = $"isp-empresa-{empresaId}-sunat"; await secretos.GuardarAsync(baseNombre + "-sol", d.ClaveSol, ct); await secretos.GuardarAsync(baseNombre + "-pfx", d.CertificadoBase64, ct); await secretos.GuardarAsync(baseNombre + "-pfx-clave", d.ClaveCertificado, ct); var c = await credenciales.ObtenerAsync(empresaId, ct) ?? new EmpresaCredencial { EmpresaId = empresaId }; c.UsuarioSol = d.UsuarioSol.Trim(); c.SecretoClaveSol = baseNombre + "-sol"; c.SecretoCertificado = baseNombre + "-pfx"; c.CertificadoVence = cert.NotAfter.ToUniversalTime(); c.CertificadoTitular = cert.Subject; if (c.Id == 0) credenciales.Agregar(c); await credenciales.GuardarCambiosAsync(ct); return Resultado<CredencialEmpresaDetalle>.Ok(new(c.UsuarioSol, c.CertificadoVence, c.CertificadoTitular, true)); }
}