namespace InvoiceSystemPE.Application.Batches;

/// <summary>
/// Solicitud de anulación de un comprobante aceptado.
/// </summary>
public sealed record VoidingRequest(string Reason);