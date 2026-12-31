namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Aceptación expresa de la fotografía completa mostrada al propietario.</summary>
public sealed record ChangeAcceptanceRequest(bool Accepts, SubscriptionOrderDetail Terms);