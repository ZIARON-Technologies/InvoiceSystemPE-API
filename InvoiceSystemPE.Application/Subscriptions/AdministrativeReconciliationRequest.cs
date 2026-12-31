namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Referencia de prueba y motivo para consultar una operación al proveedor.</summary>
public sealed record AdministrativeReconciliationRequest(string ProviderReference, string Reason);