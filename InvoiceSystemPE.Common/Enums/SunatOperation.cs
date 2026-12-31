namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Operación del servicio web de SUNAT.
/// </summary>
public enum SunatOperation : byte
{
    /// <summary>
    /// Envío de un comprobante (sendBill).
    /// </summary>
    SendBill = 1,
    /// <summary>
    /// Envío de un resumen diario o una comunicación de baja (sendSummary).
    /// </summary>
    SendSummary = 2,
    /// <summary>
    /// Consulta del estado de un ticket (getStatus).
    /// </summary>
    GetStatus = 3
}