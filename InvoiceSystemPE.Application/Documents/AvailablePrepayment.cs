namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Factura de anticipo que todavía se puede descontar en una factura final.
/// </summary>
/// <param name="PublicId">Identificador público de la factura de anticipo.</param>
/// <param name="SeriesNumber">Serie y número.</param>
/// <param name="IssueDate">Fecha de emisión.</param>
/// <param name="Currency">Moneda.</param>
/// <param name="Total">Importe total (con impuestos).</param>
/// <param name="SaleValue">Valor de venta (sin impuestos).</param>
public sealed record AvailablePrepayment(Guid PublicId, string SeriesNumber, DateTime IssueDate, string Currency, decimal Total, decimal SaleValue);