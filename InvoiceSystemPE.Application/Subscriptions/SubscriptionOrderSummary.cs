using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos de una orden y estado verificable de su pago y aplicación.</summary>
/// <param name="Order">Condiciones registradas de la orden.</param>
/// <param name="CheckoutStatus">Estado del intento, o nulo si aún no existe.</param>
/// <param name="Method">Medio del intento, o nulo si aún no existe.</param>
/// <param name="ExpiresAt">Vencimiento UTC del intento, cuando existe.</param>
/// <param name="VerifiedPayment">Indica si el proveedor confirmó el pago.</param>
/// <param name="ApplicationPending">Indica que el pago confirmado requiere aplicación o conciliación.</param>
/// <param name="Start">Inicio UTC del período aplicado.</param>
/// <param name="End">Fin UTC del período aplicado.</param>
/// <param name="Coupon">Condiciones del cupón, cuando existe.</param>
/// <param name="CouponStatus">Estado de la reserva o redención.</param>
/// <param name="Voucher">Estado de la transferencia, cuando existe una evidencia.</param>
/// <param name="PaymentIncident">Devolución, disputa o reversión detectada después del pago, si corresponde.</param>
public sealed record SubscriptionOrderSummary(SubscriptionOrderDetail Order, PaymentAttemptStatus? CheckoutStatus, PaymentAttemptMethod? Method, DateTime? ExpiresAt, bool VerifiedPayment, bool ApplicationPending, DateTime? Start, DateTime? End, CouponTerms Coupon = null, CouponRedemptionStatus? CouponStatus = null, DetailVoucher Voucher = null, CustomerPaymentIncident PaymentIncident = null);