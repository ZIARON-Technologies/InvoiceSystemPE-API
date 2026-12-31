namespace InvoiceSystemPE.Application.Panel;

/// <summary>Empresa en la vista centralizada de un usuario.</summary>
public sealed record CompanyPanelSummary(Guid PublicId, string Ruc, string LegalName, decimal MonthSales, int Issued, int Pending, int Rejected, DateTime? CertificateExpiresAt, IReadOnlyList<PanelAlert> Alerts);