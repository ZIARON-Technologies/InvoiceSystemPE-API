namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Respuesta de envío o consulta de un lote RA/RC.
/// </summary>
public sealed record SunatBatchResponse(
    SubmissionResult Result,
    string Ticket,
    string Code,
    string Message,
    byte[] Cdr,
    int DurationMs);