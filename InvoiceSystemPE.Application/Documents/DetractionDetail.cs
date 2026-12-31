namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Detracción informada en la factura.
/// </summary>
/// <param name="Code">Catálogo 54.</param>
/// <param name="Percentage">Porcentaje.</param>
/// <param name="Amount">Monto a depositar en soles.</param>
/// <param name="Account">Cuenta en el Banco de la Nación.</param>
/// <param name="PaymentMethod">Catálogo 59.</param>
public sealed record DetractionDetail(string Code, decimal Percentage, decimal Amount, string Account, string PaymentMethod);