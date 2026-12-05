namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Indica configuración local de medios de pago, sin comprobar conectividad ni autorización del proveedor.</summary>
/// <param name="CheckoutPruebaConfigurado">Checkout por orden (Culqi) configurado.</param>
/// <param name="CargoPruebaConfigurado">Cargo con token (Culqi) configurado.</param>
/// <param name="TransferenciaConfigurada">Transferencia con voucher configurada.</param>
/// <param name="IzipayPruebaConfigurado">Sesión de Izipay configurada (no implica que el contrato esté validado).</param>
/// <param name="Autenticacion3DSConfigurada">
/// Continuación 3DS de cargos habilitada y con el contrato del desafío configurado. Es la única señal para ofrecer el
/// desafío: tener cargos disponibles no implica 3DS.
/// </param>
public sealed record DisponibilidadPagos(bool CheckoutPruebaConfigurado, bool CargoPruebaConfigurado, bool TransferenciaConfigurada, bool IzipayPruebaConfigurado = false, bool Autenticacion3DSConfigurada = false);