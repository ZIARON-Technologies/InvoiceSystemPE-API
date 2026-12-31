namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos mínimos necesarios para identificar una transferencia pendiente.</summary>
/// <param name="PublicId">Identificador del voucher.</param>
/// <param name="PublicIdAccount">Identificador público de la cuenta.</param>
/// <param name="NameAccount">Nombre de la cuenta titular.</param>
/// <param name="PublicIdOrder">Identificador público de la orden.</param>
/// <param name="Plan">Nombre del plan solicitado.</param>
/// <param name="Cycle">Ciclo de la orden.</param>
/// <param name="Amount">Importe esperado en soles.</param>
/// <param name="ReceivedAt">Fecha UTC de recepción.</param>
/// <param name="Destination">Destino indicado por el titular, si existe.</param>
public sealed record VoucherReview(Guid PublicId, Guid PublicIdAccount, string NameAccount, Guid PublicIdOrder, string Plan, string Cycle, decimal Amount, DateTime ReceivedAt, TransferDestinationDetail Destination = null);