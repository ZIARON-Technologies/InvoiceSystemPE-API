namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Referencia proporcionada para localizar un pago de prueba con resultado ambiguo.</summary>
/// <param name="ProviderReference">Identificador de la orden del proveedor obtenido mediante soporte.</param>
public sealed record PaymentReconciliationRequest(string ProviderReference);