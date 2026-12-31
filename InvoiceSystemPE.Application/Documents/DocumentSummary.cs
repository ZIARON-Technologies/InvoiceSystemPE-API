using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Un comprobante en la lista.
/// </summary>
/// <param name="PublicId">Identificador para la API.</param>
/// <param name="DocumentType">Catálogo 01.</param>
/// <param name="Series">Serie.</param>
/// <param name="Number">Número.</param>
/// <param name="SeriesNumber">Para mostrar, con el número a 8 dígitos: "F001-00000025".</param>
/// <param name="IssueDate">Fecha y hora de emisión (hora de Perú).</param>
/// <param name="CustomerDocumentType">Tipo de documento del cliente.</param>
/// <param name="CustomerDocumentNumber">Número de documento del cliente.</param>
/// <param name="CustomerName">Nombre del cliente.</param>
/// <param name="Currency">Moneda.</param>
/// <param name="Total">Importe total.</param>
/// <param name="Status">Estado en SUNAT.</param>
/// <param name="SunatMessage">Último mensaje de SUNAT, en lenguaje claro.</param>
/// <param name="NextAttemptAt">Cuándo se reintentará el envío solo (UTC); <c>null</c> si no se reintentará.</param>
public sealed record DocumentSummary(
    Guid PublicId,
    string DocumentType,
    string Series,
    int Number,
    string SeriesNumber,
    DateTime IssueDate,
    string CustomerDocumentType,
    string CustomerDocumentNumber,
    string CustomerName,
    string Currency,
    decimal Total,
    DocumentStatus Status,
    string SunatMessage,
    DateTime? NextAttemptAt)
{
    /// <summary>Anulación solicitada, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public DocumentState State { get; init; }
}