namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Indica configuración local de medios de pago, sin comprobar conectividad ni autorización del proveedor.</summary>
/// <param name="ConfiguredTestCheckout">Checkout por orden (Culqi) configurado.</param>
/// <param name="ConfiguredTestCharge">Cargo con token (Culqi) configurado.</param>
/// <param name="ConfiguredTransfer">Transferencia con voucher configurada.</param>
/// <param name="ConfiguredTestIzipay">Sesión de Izipay configurada (no implica que el contrato esté validado).</param>
/// <param name="ThreeDsAuthenticationConfigured">
/// Continuación 3DS de cargos habilitada y con el contrato del desafío configurado. Es la única señal para ofrecer el
/// desafío: tener cargos disponibles no implica 3DS.
/// </param>
public sealed record PaymentAvailability(bool ConfiguredTestCheckout, bool ConfiguredTestCharge, bool ConfiguredTransfer, bool ConfiguredTestIzipay = false, bool ThreeDsAuthenticationConfigured = false);