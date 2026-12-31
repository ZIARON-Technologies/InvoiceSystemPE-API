namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Cierre administrativo de un intento de pago sin cobro.</summary>
/// <param name="Reason">Qué se revisó (por ejemplo, el panel del proveedor) y por qué no hubo cobro.</param>
/// <param name="ConfirmsWithoutCharge">El operador confirma que comprobó en el proveedor que no hubo cobro.</param>
public sealed record AttemptClosingRequest(string Reason, bool ConfirmsWithoutCharge);