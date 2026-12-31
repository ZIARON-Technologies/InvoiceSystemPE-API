using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos de una orden y estado verificable de su pago y aplicación.</summary>
/// <param name="Orden">Condiciones registradas de la orden.</param>
/// <param name="EstadoCheckout">Estado del intento, o nulo si aún no existe.</param>
/// <param name="Medio">Medio del intento, o nulo si aún no existe.</param>
/// <param name="ExpiraEl">Vencimiento UTC del intento, cuando existe.</param>
/// <param name="PagoVerificado">Indica si el proveedor confirmó el pago.</param>
/// <param name="PendienteAplicacion">Indica que el pago confirmado requiere aplicación o conciliación.</param>
/// <param name="Inicio">Inicio UTC del período aplicado.</param>
/// <param name="Fin">Fin UTC del período aplicado.</param>
/// <param name="Cupon">Condiciones del cupón, cuando existe.</param>
/// <param name="EstadoCupon">Estado de la reserva o redención.</param>
/// <param name="Voucher">Estado de la transferencia, cuando existe una evidencia.</param>
/// <param name="IncidenciaPago">Devolución, disputa o reversión detectada después del pago, si corresponde.</param>
public sealed record OrdenContratacionResumen(OrdenContratacionDetalle Orden, EstadoIntentoPago? EstadoCheckout, MedioIntentoPago? Medio, DateTime? ExpiraEl, bool PagoVerificado, bool PendienteAplicacion, DateTime? Inicio, DateTime? Fin, CondicionesCupon Cupon = null, EstadoRedencionCupon? EstadoCupon = null, VoucherDetalle Voucher = null, IncidenciaPagoCliente IncidenciaPago = null);