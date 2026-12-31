namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de un resumen diario o de una comunicación de baja.
/// </summary>
public enum BatchSubmissionStatus : byte
{
    /// <summary>
    /// XML generado y firmado, todavía sin enviar.
    /// </summary>
    Generated = 1,
    /// <summary>
    /// Enviado; SUNAT devolvió un ticket por consultar.
    /// </summary>
    Sent = 2,
    /// <summary>
    /// SUNAT lo aceptó.
    /// </summary>
    Accepted = 3,
    /// <summary>
    /// SUNAT lo rechazó.
    /// </summary>
    Rejected = 4,
    /// <summary>
    /// No se pudo enviar o consultar; se reintenta automáticamente.
    /// </summary>
    SubmissionError = 5
}