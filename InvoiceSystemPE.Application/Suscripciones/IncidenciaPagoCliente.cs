namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Incidencia posterior a un pago verificado, sin datos sensibles del proveedor.</summary>
public sealed record IncidenciaPagoCliente(bool RevisionRequerida, decimal ImporteDevuelto, bool DisputaDetectada, bool ReversionDetectada);