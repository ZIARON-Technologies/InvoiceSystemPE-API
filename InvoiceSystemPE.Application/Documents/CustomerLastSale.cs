namespace InvoiceSystemPE.Application.Documents;

/// <summary>Última venta (factura o boleta) a un cliente, para repetir sus ítems.</summary>
/// <param name="SeriesNumber">Serie y número del comprobante.</param>
/// <param name="IssueDate">Fecha de emisión (hora de Perú).</param>
/// <param name="Currency">Moneda de la venta.</param>
/// <param name="Items">Ítems en el orden en que se emitieron.</param>
public sealed record CustomerLastSale(string SeriesNumber, DateTime IssueDate, string Currency, IReadOnlyList<LastSaleItem> Items);