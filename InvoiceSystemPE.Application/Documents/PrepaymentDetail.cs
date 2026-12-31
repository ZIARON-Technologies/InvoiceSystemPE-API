namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Anticipo descontado en una factura.
/// </summary>
/// <param name="SeriesNumber">Serie y número de la factura de anticipo.</param>
/// <param name="PaymentDate">Fecha del anticipo.</param>
/// <param name="Total">Importe total del anticipo.</param>
public sealed record PrepaymentDetail(string SeriesNumber, DateOnly PaymentDate, decimal Total);