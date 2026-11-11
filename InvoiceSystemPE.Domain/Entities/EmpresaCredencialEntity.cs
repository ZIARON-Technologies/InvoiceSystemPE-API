using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Referencias a las credenciales de la empresa. Aquí NUNCA se guarda el certificado,
/// su contraseña ni la clave SOL: solo el nombre del secreto en Key Vault.
/// </summary>
public class EmpresaCredencialEntity : AuditableEntity, IPerteneceAEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public string? UsuarioSol { get; set; }
    /// <summary>Nombre del secreto en Key Vault con la clave SOL.</summary>
    public string? SecretoClaveSol { get; set; }
    /// <summary>Nombre del secreto en Key Vault con el certificado (.pfx) y su contraseña.</summary>
    public string? SecretoCertificado { get; set; }
    public DateTime? CertificadoVence { get; set; }
    public string? CertificadoTitular { get; set; }
    public string? OseUrl { get; set; }

    public EmpresaEntity Empresa { get; set; } = null!;
}
