using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Fila de un comprobante para el panel, los reportes y la exportación.
/// </summary>
public sealed record DocumentReportRow(Guid PublicId, string DocumentType, string Series, int Number, DateTime IssueDate, string CustomerName, string CustomerDocumentNumber, string Currency, decimal Total, DocumentStatus Status, string SunatMessage)
{
    /// <summary>Identificador interno (para leer notas y anulación de los últimos comprobantes).</summary>
    public long Id { get; init; }

    /// <summary>En una nota: serie y número del comprobante que modifica ("F001-00000001").</summary>
    public string ModifiedDocument { get; init; }
}