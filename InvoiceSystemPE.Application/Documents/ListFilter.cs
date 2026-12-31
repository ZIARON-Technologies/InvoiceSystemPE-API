using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Filtros de la lista de comprobantes.
/// </summary>
public sealed record ListFilter(string DocumentType, DocumentStatus? Status, DateOnly? From, DateOnly? Until, string Search)
{
    /// <summary>Notas o anulación del comprobante.</summary>
    public DocumentStateFilter? State { get; init; }
}