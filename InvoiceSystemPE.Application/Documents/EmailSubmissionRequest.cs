namespace InvoiceSystemPE.Application.Documents;

/// <summary>Correo al que se envía el comprobante; si se omite, se usa el del cliente del comprobante.</summary>
/// <param name="Email">Correo de destino (opcional).</param>
public sealed record EmailSubmissionRequest(string Email);