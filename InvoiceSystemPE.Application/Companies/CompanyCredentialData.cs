namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Contiene las credenciales SUNAT y el certificado digital que una empresa solicita guardar.
/// </summary>
/// <param name="SolUser">Usuario SOL de la empresa.</param>
/// <param name="SolPassword">Clave SOL que se almacenará mediante el proveedor de secretos.</param>
/// <param name="Base64Certificate">Contenido Base64 del certificado digital PFX.</param>
/// <param name="CertificatePassword">Contraseña del certificado digital.</param>
public sealed record CompanyCredentialData(string SolUser, string SolPassword, string Base64Certificate, string CertificatePassword);