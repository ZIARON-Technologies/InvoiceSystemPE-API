namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Ciclo de vida de un comprobante.
/// </summary>
public enum DocumentStatus : byte
{
    /// <summary>
    /// Borrador: todavía no se generó el XML.
    /// </summary>
    Draft = 1,
    /// <summary>
    /// XML generado y firmado.
    /// </summary>
    Generated = 2,
    /// <summary>
    /// Listo para enviar a SUNAT.
    /// </summary>
    SubmissionPending = 3,
    /// <summary>
    /// Enviado; se espera la respuesta de SUNAT.
    /// </summary>
    Sent = 4,
    /// <summary>
    /// SUNAT lo aceptó.
    /// </summary>
    Accepted = 5,
    /// <summary>
    /// SUNAT lo aceptó con observaciones.
    /// </summary>
    AcceptedWithObservations = 6,
    /// <summary>
    /// SUNAT lo rechazó; no tiene validez.
    /// </summary>
    Rejected = 7,
    /// <summary>
    /// No se pudo enviar; se reintenta automáticamente.
    /// </summary>
    SubmissionError = 8,
    /// <summary>
    /// Anulado con una comunicación de baja o un resumen diario.
    /// </summary>
    Voided = 9
}