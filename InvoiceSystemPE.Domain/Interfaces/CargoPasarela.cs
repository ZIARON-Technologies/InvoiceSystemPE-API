namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Información mínima de un cargo consultado al proveedor, sin datos de tarjeta.</summary>
/// <param name="Id">Identificador del cargo de prueba.</param>
/// <param name="Centimos">Monto inicial en céntimos.</param>
/// <param name="CentimosActuales">Monto actual del cargo en céntimos.</param>
/// <param name="Moneda">Moneda del cargo.</param>
/// <param name="OrdenId">Identificador de la orden incluido en la metadata.</param>
/// <param name="Capturado">Indica que el proveedor informa captura.</param>
/// <param name="Pagado">Indica que el proveedor informa pago.</param>
/// <param name="EnDisputa">Indica que el cargo está en disputa.</param>
/// <param name="CentimosDevueltos">Importe devuelto, si el proveedor lo informa.</param>
public sealed record CargoPasarela(string Id, long Centimos, long CentimosActuales, string Moneda, Guid OrdenId, bool Capturado, bool Pagado, bool EnDisputa, long CentimosDevueltos);