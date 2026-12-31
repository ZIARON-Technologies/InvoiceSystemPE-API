namespace InvoiceSystemPE.Domain.Models;

/// <summary>Empresa con certificado digital por vencer y sus administradores (para avisarles por correo).</summary>
/// <param name="CompanyId">Empresa.</param>
/// <param name="AccountId">Cuenta dueña.</param>
/// <param name="LegalName">Razón social.</param>
/// <param name="CertificateExpiresAt">Vencimiento del certificado (UTC).</param>
/// <param name="Admins">Correo y nombre de los administradores activos.</param>
public sealed record ExpiringCertificate(int CompanyId, int AccountId, string LegalName, DateTime CertificateExpiresAt, IReadOnlyList<(string Email, string Name)> Admins);