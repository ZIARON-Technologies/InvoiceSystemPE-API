namespace InvoiceSystemPE.Application.Panel;

/// <summary>Cantidad e importe del mes de un tipo de comprobante.</summary>
/// <param name="DocumentType">Catálogo 01.</param>
/// <param name="Name">Nombre del tipo.</param>
/// <param name="Quantity">Comprobantes aceptados del tipo.</param>
/// <param name="Total">Importe en soles (sin signo).</param>
public sealed record PanelTypeCount(string DocumentType, string Name, int Quantity, decimal Total);