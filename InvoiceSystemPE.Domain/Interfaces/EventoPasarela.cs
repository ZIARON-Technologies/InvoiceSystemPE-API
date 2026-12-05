namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Evento consultado directamente al proveedor de pagos.</summary>
/// <param name="Id">Identificador del evento.</param>
/// <param name="Tipo">Tipo de evento reportado por el proveedor.</param>
/// <param name="ReferenciaOrden">Identificador de la orden relacionada.</param>
/// <param name="ReferenciaCargo">Identificador del cargo asociado, cuando el evento es de devolución.</param>
public sealed record EventoPasarela(string Id, string Tipo, string ReferenciaOrden, string ReferenciaCargo = null);