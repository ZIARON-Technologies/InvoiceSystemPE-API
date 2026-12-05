namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Decisión de un operador de plataforma sobre una transferencia.</summary>
/// <param name="Aprobar">Indica si se confirma la transferencia o se rechaza el voucher.</param>
/// <param name="Motivo">Motivo de la decisión sin incluir datos sensibles.</param>
/// <param name="EntidadBancaria">Identificador de la entidad donde se recibió el pago, obligatorio para aprobar.</param>
/// <param name="ReferenciaBancaria">Número de operación verificado en el banco, obligatorio para aprobar.</param>
/// <param name="ImporteConfirmado">Importe comprobado por el operador, obligatorio para aprobar.</param>
public sealed record SolicitudResolucionVoucher(bool Aprobar, string Motivo, string EntidadBancaria, string ReferenciaBancaria, decimal? ImporteConfirmado);