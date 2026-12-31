using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Comprobante reciente del panel.</summary>
public sealed record PanelDocument(Guid PublicId, string DocumentType, string SeriesNumber, DateTime IssueDate, string CustomerName, string CustomerDocumentNumber, string Currency, decimal Total, DocumentStatus Status)
{
    /// <summary>Nombre del tipo ("Factura electrónica").</summary>
    public string NameType { get; init; }

    /// <summary>Anulación pedida, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public DocumentState State { get; init; }
}