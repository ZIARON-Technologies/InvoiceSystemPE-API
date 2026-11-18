namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de un resumen diario o de una comunicación de baja.
/// </summary>
public enum EstadoEnvioLote : byte
{
    Generado = 1,
    /// <summary>
    /// Enviado; SUNAT devolvió un ticket por consultar.
    /// </summary>
    Enviado = 2,
    Aceptado = 3,
    Rechazado = 4,
    ErrorEnvio = 5
}