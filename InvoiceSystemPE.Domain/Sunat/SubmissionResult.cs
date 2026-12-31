namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Cómo terminó el envío de un comprobante a SUNAT.
/// </summary>
public enum SubmissionResult
{
    /// <summary>
    /// SUNAT lo aceptó sin observaciones (el CDR trae código 0).
    /// </summary>
    Accepted = 1,

    /// <summary>
    /// SUNAT lo aceptó, pero con observaciones (códigos 4000 en adelante). Es válido.
    /// </summary>
    AcceptedWithObservations,

    /// <summary>
    /// SUNAT lo rechazó (códigos 2000 a 3999). El número queda usado: hay que emitir otro comprobante corregido.
    /// </summary>
    Rejected,

    /// <summary>
    /// SUNAT no lo recibió por un problema que hay que corregir antes de volver a enviarlo: usuario SOL, formato
    /// del archivo, etc. (códigos 0101 a 1999). Reintentar sin corregir daría el mismo error.
    /// </summary>
    NotReceived,

    /// <summary>
    /// No hubo respuesta válida (sin conexión, tiempo agotado o servicio de SUNAT caído). Se reintenta solo.
    /// </summary>
    TemporaryError,
    /// <summary>SUNAT recibió el envío GRE y aún debe generar su CDR.</summary>
    InProcess
}