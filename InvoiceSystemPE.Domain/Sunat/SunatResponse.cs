namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Respuesta de SUNAT a un envío, ya interpretada.
/// </summary>
/// <param name="Result">Cómo terminó el envío.</param>
/// <param name="Code">Código de SUNAT (0 si fue aceptado); <c>null</c> si no hubo respuesta.</param>
/// <param name="Message">Mensaje en lenguaje claro para el usuario final.</param>
/// <param name="SunatMessage">Texto original de SUNAT (o del error de comunicación), para soporte.</param>
/// <param name="Observations">Observaciones del CDR (solo si fue aceptado con observaciones).</param>
/// <param name="Cdr">ZIP con la constancia de recepción (CDR) tal como la devolvió SUNAT, si la hubo.</param>
/// <param name="DurationMs">Lo que tardó la llamada, en milisegundos.</param>
/// <param name="QrLink">Guía de remisión: enlace de consulta que SUNAT incluye en el CDR para el QR.</param>
public sealed record SunatResponse(
    SubmissionResult Result,
    string Code,
    string Message,
    string SunatMessage,
    IReadOnlyList<SunatObservation> Observations,
    byte[] Cdr,
    int DurationMs,
    string QrLink = null);