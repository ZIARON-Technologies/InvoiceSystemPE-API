namespace InvoiceSystemPE.Application.Panel;

/// <summary>Alerta operativa no intrusiva para el panel.</summary>
public sealed record PanelAlert(string Type, string Title, string Message, string Path, string TitleCode = null, string MessageCode = null);