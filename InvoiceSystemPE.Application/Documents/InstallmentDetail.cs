namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Una cuota del comprobante emitido.
/// </summary>
public sealed record InstallmentDetail(int Number, decimal Amount, DateOnly DueDate);