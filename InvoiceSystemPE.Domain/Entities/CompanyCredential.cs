using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Referencias a las credenciales de la empresa. Aquí NUNCA se guarda el certificado, su contraseña ni la clave SOL:
/// solo el nombre de cada secreto en <see cref="Interfaces.ISecretStore"/> (tabla <c>Secreto</c> cifrada o Key Vault).
/// </summary>
public class CompanyCredential : AuditableEntity, ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SolUser { get; set; }

    /// <summary>
    /// Nombre del secreto con la clave SOL.
    /// </summary>
    public string SolPasswordSecret { get; set; }

    /// <summary>
    /// Nombre del secreto con el certificado (.pfx en Base64); su contraseña va en el mismo nombre con <c>-clave</c>.
    /// </summary>
    public string CertificateSecret { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? CertificateExpiresAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string HolderCertificate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string OseUrl { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }
}