namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Ciclo de vida de un comprobante.
/// </summary>
public enum EstadoComprobante : byte
{
    Borrador = 1,
    /// <summary>
    /// XML generado y firmado.
    /// </summary>
    Generado = 2,
    PendienteEnvio = 3,
    Enviado = 4,
    Aceptado = 5,
    AceptadoConObservaciones = 6,
    Rechazado = 7,
    /// <summary>
    /// No se pudo enviar; se reintenta automáticamente.
    /// </summary>
    ErrorEnvio = 8,
    Anulado = 9
}