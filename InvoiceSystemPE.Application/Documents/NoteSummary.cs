using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Nota asociada a un comprobante, para mostrar su trazabilidad.
/// </summary>
public sealed record NoteSummary(
    Guid PublicId,
    string DocumentType,
    string SeriesNumber,
    DateTime IssueDate,
    string ReasonCode,
    string DescriptionReason,
    decimal Total,
    DocumentStatus Status);