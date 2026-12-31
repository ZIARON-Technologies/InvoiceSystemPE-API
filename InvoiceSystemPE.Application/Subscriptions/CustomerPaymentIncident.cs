namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Incidencia posterior a un pago verificado, sin datos sensibles del proveedor.</summary>
public sealed record CustomerPaymentIncident(bool RequiredReview, decimal ReturnedAmount, bool DisputeDetected, bool ReversalDetected);