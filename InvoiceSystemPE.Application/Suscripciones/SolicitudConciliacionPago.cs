namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Referencia proporcionada para localizar un pago de prueba con resultado ambiguo.</summary>
/// <param name="ReferenciaProveedor">Identificador de la orden del proveedor obtenido mediante soporte.</param>
public sealed record SolicitudConciliacionPago(string ReferenciaProveedor);