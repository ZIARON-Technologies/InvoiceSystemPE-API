namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Estado del intento Izipay de una orden, sin token ni datos del proveedor.</summary>
/// <param name="Status">preparando, preparado, unknown-result, closed-without-payment, payment-recorded o in-review.</param>
/// <param name="Transaction">Identificador de transacción del comercio.</param>
/// <param name="OrderNumber">Número de orden enviado a Izipay.</param>
/// <param name="SessionExpiresAt">Vencimiento UTC de la sesión.</param>
/// <param name="RegisteredPayment">Hay un pago verificado por notificación firmada.</param>
/// <param name="RequiredReview">El pago quedó para revisión (no activa el plan).</param>
public sealed record IzipaySessionStatus(string Status, string Transaction, string OrderNumber, DateTime SessionExpiresAt, bool RegisteredPayment, bool RequiredReview);