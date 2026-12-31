namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Webhook visible para el cliente. El secreto solo se retorna al crearlo o regenerarlo.</summary>
public sealed record DetailWebhook(Guid PublicId, string Url, IReadOnlyList<string> Events, bool Active, DateTime? LastDeliveryAt, string Secret = null);