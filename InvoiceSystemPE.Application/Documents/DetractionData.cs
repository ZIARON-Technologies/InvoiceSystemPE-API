namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Detracción de una factura con tipo de operación 1001.
/// </summary>
/// <param name="Code">Catálogo 54: bien o servicio sujeto a detracción.</param>
/// <param name="Percentage">Porcentaje de detracción.</param>
/// <param name="Account">Cuenta de detracciones en el Banco de la Nación (si se omite, se usa la de la empresa).</param>
/// <param name="PaymentMethod">Catálogo 59 (001 depósito en cuenta por defecto).</param>
public sealed record DetractionData(string Code, decimal Percentage, string Account, string PaymentMethod);