namespace InvoiceSystemPE.Application.Panel;

/// <summary>Datos que alimentan el panel de una empresa.</summary>
public sealed record CompanyPanel(decimal TodaySales, decimal MonthSales, int TodayIssued, int Pending, int Rejected, IReadOnlyList<PanelDailySale> WeekSales, IReadOnlyList<PanelDocument> LastDocuments, IReadOnlyList<PanelAlert> Alerts)
{
    /// <summary>Ventas netas en soles de ayer, para comparar con hoy.</summary>
    public decimal YesterdaySales { get; init; }

    /// <summary>Ventas netas del mes en dólares (no se mezclan con los soles).</summary>
    public decimal DollarsMonthSales { get; init; }

    /// <summary>Comprobantes del mes por tipo (emitidos, sin contar rechazados ni anulados).</summary>
    public IReadOnlyList<PanelTypeCount> ByType { get; init; } = [];

    /// <summary>Comprobantes anulados en el mes.</summary>
    public int Voided { get; init; }
}