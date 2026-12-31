namespace InvoiceSystemPE.Domain.Models;

/// <summary>Información mínima de un cargo consultado al proveedor, sin datos de tarjeta.</summary>
/// <param name="Id">Identificador del cargo de prueba.</param>
/// <param name="Cents">Monto inicial en céntimos.</param>
/// <param name="CurrentCents">Monto actual del cargo en céntimos.</param>
/// <param name="Currency">Moneda del cargo.</param>
/// <param name="OrderId">Identificador de la orden incluido en la metadata.</param>
/// <param name="Captured">Indica que el proveedor informa captura.</param>
/// <param name="Paid">Indica que el proveedor informa pago.</param>
/// <param name="InDispute">Indica que el cargo está en disputa.</param>
/// <param name="ReturnedCents">Importe devuelto, si el proveedor lo informa.</param>
public sealed record GatewayCharge(string Id, long Cents, long CurrentCents, string Currency, Guid OrderId, bool Captured, bool Paid, bool InDispute, long ReturnedCents);