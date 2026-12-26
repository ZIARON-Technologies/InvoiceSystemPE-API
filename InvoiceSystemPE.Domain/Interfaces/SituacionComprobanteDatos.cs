using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Lo que le pasó a un comprobante después de emitirlo: su última solicitud de anulación y cuántas notas lo modifican.
/// </summary>
/// <param name="ComprobanteId">Comprobante.</param>
/// <param name="EstadoAnulacion">Estado del último lote (baja o resumen) que lo anula; <c>null</c> si no se pidió.</param>
/// <param name="LoteAnulacion">Identificador de ese lote (RA-… o RC-…).</param>
/// <param name="MensajeAnulacion">Mensaje de SUNAT de ese lote.</param>
/// <param name="NotasCredito">Notas de crédito vigentes (no rechazadas ni anuladas) que lo modifican.</param>
/// <param name="NotasDebito">Notas de débito vigentes que lo modifican.</param>
public sealed record SituacionComprobanteDatos(
    long ComprobanteId,
    EstadoEnvioLote? EstadoAnulacion,
    string LoteAnulacion,
    string MensajeAnulacion,
    int NotasCredito,
    int NotasDebito);