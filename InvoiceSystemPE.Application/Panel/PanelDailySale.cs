namespace InvoiceSystemPE.Application.Panel;

/// <summary>Venta aceptada por día, en la moneda original cuando es PEN.</summary>
public sealed record PanelDailySale(DateOnly Date, decimal Total);