namespace InvoiceSystemPE.Application.Documents;

/// <summary>Vista mínima, sin datos personales, del comprobante disponible desde un enlace público temporal.</summary>
public sealed record PublicSharedDocument(string DocumentType, string SeriesNumber, DateOnly IssueDate, string Currency, decimal Total, DateTime ExpiresAt);