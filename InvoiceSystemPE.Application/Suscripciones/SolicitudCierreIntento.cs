namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Cierre administrativo de un intento de pago sin cobro.</summary>
/// <param name="Motivo">Qué se revisó (por ejemplo, el panel del proveedor) y por qué no hubo cobro.</param>
/// <param name="ConfirmaSinCobro">El operador confirma que comprobó en el proveedor que no hubo cobro.</param>
public sealed record SolicitudCierreIntento(string Motivo, bool ConfirmaSinCobro);