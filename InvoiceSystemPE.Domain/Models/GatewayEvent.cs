namespace InvoiceSystemPE.Domain.Models;

/// <summary>Evento consultado directamente al proveedor de pagos.</summary>
/// <param name="Id">Identificador del evento.</param>
/// <param name="Type">Tipo de evento reportado por el proveedor.</param>
/// <param name="OrderReference">Identificador de la orden relacionada.</param>
/// <param name="ChargeReference">Identificador del cargo asociado, cuando el evento es de devolución.</param>
public sealed record GatewayEvent(string Id, string Type, string OrderReference, string ChargeReference = null);