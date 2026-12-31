using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Fila visible/exportable de una venta.</summary>
public sealed record SaleReportRow(string Date, string DocumentType, string SeriesNumber, string Customer, string CustomerDocument, string Currency, decimal Total, DocumentStatus Status, string SunatMessage)
{
    /// <summary>Identificador público, para abrir el comprobante.</summary>
    public Guid PublicId { get; init; }

    /// <summary>Nombre del tipo ("Nota de crédito electrónica").</summary>
    public string NameType { get; init; }

    /// <summary>Estado en palabras del usuario.</summary>
    public string NameStatus { get; init; }

    /// <summary>Importe que suma a las ventas: negativo en la nota de crédito; cero si no fue aceptado.</summary>
    public decimal NetAmount { get; init; }

    /// <summary>En una nota: el comprobante que modifica.</summary>
    public string ModifiedDocument { get; init; }
}