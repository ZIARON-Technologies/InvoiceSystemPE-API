namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Percepción informada en la factura (importes en soles).
/// </summary>
/// <param name="Code">Régimen (catálogo 53).</param>
/// <param name="Percentage">Tasa.</param>
/// <param name="Base">Base imponible.</param>
/// <param name="Amount">Monto percibido.</param>
/// <param name="Total">Total a cobrar con la percepción.</param>
public sealed record PerceptionDetail(string Code, decimal Percentage, decimal Base, decimal Amount, decimal Total);