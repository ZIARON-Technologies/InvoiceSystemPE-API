using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Referencias a las credenciales de la empresa. Aquí NUNCA se guarda el certificado,
/// su contraseña ni la clave SOL: solo el nombre del secreto en Key Vault.
/// </summary>
public class EmpresaCredencial : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string UsuarioSol { get; set; }

    /// <summary>
    /// Nombre del secreto en Key Vault con la clave SOL.
    /// </summary>
    public string SecretoClaveSol { get; set; }

    /// <summary>
    /// Nombre del secreto en Key Vault con el certificado (.pfx) y su contraseña.
    /// </summary>
    public string SecretoCertificado { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? CertificadoVence { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CertificadoTitular { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string OseUrl { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;
}