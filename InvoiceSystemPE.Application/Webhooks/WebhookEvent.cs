namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Evento al que se puede suscribir un webhook.</summary>
public sealed record WebhookEvent(string Code, string Description);