namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Estado observado en el proveedor sin declarar que se haya eliminado la tarjeta.</summary>
public sealed record CardDeletionStatus(bool ActiveInProvider, DateTime QueriedAt);