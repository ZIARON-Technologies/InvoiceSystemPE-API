namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos mínimos necesarios para identificar una transferencia pendiente.</summary>
/// <param name="IdPublico">Identificador del voucher.</param>
/// <param name="CuentaIdPublico">Identificador público de la cuenta.</param>
/// <param name="CuentaNombre">Nombre de la cuenta titular.</param>
/// <param name="OrdenIdPublico">Identificador público de la orden.</param>
/// <param name="Plan">Nombre del plan solicitado.</param>
/// <param name="Ciclo">Ciclo de la orden.</param>
/// <param name="Importe">Importe esperado en soles.</param>
/// <param name="RecibidoEl">Fecha UTC de recepción.</param>
/// <param name="Destino">Destino indicado por el titular, si existe.</param>
public sealed record VoucherRevision(Guid IdPublico, Guid CuentaIdPublico, string CuentaNombre, Guid OrdenIdPublico, string Plan, string Ciclo, decimal Importe, DateTime RecibidoEl, DestinoTransferenciaDetalle Destino = null);