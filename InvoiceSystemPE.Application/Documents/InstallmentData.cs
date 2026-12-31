namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Cuota de una factura al crédito.
/// </summary>
/// <param name="Amount">Monto de la cuota.</param>
/// <param name="DueDate">Fecha de pago; posterior a la de emisión.</param>
public sealed record InstallmentData(decimal Amount, DateOnly DueDate);