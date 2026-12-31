namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resumen de una empresa a la que el usuario tiene acceso.</summary>
public sealed record MulticompanySummaryRow(Guid CompanyPublicId, string Ruc, string LegalName, decimal SalesTotal, int Issued, int Pending, int Rejected, DateTime? CertificateExpiresAt);