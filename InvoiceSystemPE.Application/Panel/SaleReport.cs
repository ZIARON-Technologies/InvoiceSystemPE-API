namespace InvoiceSystemPE.Application.Panel;

/// <summary>Reporte de comprobantes de una empresa por período.</summary>
public sealed record SaleReport(DateOnly From, DateOnly Until, decimal AcceptedTotal, int Issued, int Pending, int Rejected, IReadOnlyList<SaleReportRow> Documents)
{
    /// <summary>Ventas netas en dólares del período (la nota de crédito resta).</summary>
    public decimal DollarsTotal { get; init; }

    /// <summary>Comprobantes anulados del período.</summary>
    public int Voided { get; init; }
}