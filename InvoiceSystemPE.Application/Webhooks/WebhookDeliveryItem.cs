using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Una entrega (intento de aviso) de un webhook, para el historial.</summary>
public sealed record WebhookDeliveryItem(Guid PublicId, string Event, string EventId, WebhookDeliveryStatus Status, int Attempts, int? ResponseCode, DateTime? DeliveredAt, DateTime? NextAttemptAt);