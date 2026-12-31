namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Resume la configuración de credenciales SUNAT de una empresa sin exponer secretos.
/// </summary>
/// <param name="SolUser">Usuario SOL configurado para el envío a SUNAT.</param>
/// <param name="CertificateExpiresAt">Fecha UTC de vencimiento del certificado digital.</param>
/// <param name="HolderCertificate">Titular declarado en el certificado digital.</param>
/// <param name="Configured">Indica si la empresa ya tiene credenciales almacenadas.</param>
public sealed record CompanyCredentialDetail(string SolUser, DateTime? CertificateExpiresAt, string HolderCertificate, bool Configured);