namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Decisión de un operador de plataforma sobre una transferencia.</summary>
/// <param name="Approve">Indica si se confirma la transferencia o se rechaza el voucher.</param>
/// <param name="Reason">Motivo de la decisión sin incluir datos sensibles.</param>
/// <param name="BankEntity">Identificador de la entidad donde se recibió el pago, obligatorio para aprobar.</param>
/// <param name="BankReference">Número de operación verificado en el banco, obligatorio para aprobar.</param>
/// <param name="ConfirmedAmount">Importe comprobado por el operador, obligatorio para aprobar.</param>
public sealed record VoucherResolutionRequest(bool Approve, string Reason, string BankEntity, string BankReference, decimal? ConfirmedAmount);