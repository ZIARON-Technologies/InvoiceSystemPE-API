namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Datos para registrar o editar un destino de eventos.</summary>
public sealed record WebhookData(string Url, IReadOnlyList<string> Events, bool Active);