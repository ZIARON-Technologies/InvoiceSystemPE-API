using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Intento auditable e idempotente de notificar un evento a un webhook.</summary>
public class WebhookDelivery : ICompanyOwned
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }
    /// <summary>
    /// Identificador público que expone la API.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();
    /// <summary>
    /// Empresa dueña del registro.
    /// </summary>
    public int CompanyId { get; set; }
    /// <summary>
    /// Webhook al que se envía.
    /// </summary>
    public long WebhookId { get; set; }
    /// <summary>
    /// Nombre del evento ("document.accepted").
    /// </summary>
    public string Event { get; set; }
    /// <summary>
    /// Nombre del evento ("document.accepted").
    /// </summary>
    public string EventId { get; set; }
    /// <summary>
    /// Contenido JSON que se envía.
    /// </summary>
    public string Load { get; set; }
    /// <summary>
    /// Estado de la entrega.
    /// </summary>
    public WebhookDeliveryStatus Status { get; set; } = WebhookDeliveryStatus.Pending;
    /// <summary>
    /// Intentos realizados.
    /// </summary>
    public int Attempts { get; set; }
    /// <summary>
    /// Fecha (UTC) del próximo intento.
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }
    /// <summary>
    /// Fecha (UTC) en que se entregó.
    /// </summary>
    public DateTime? DeliveredAt { get; set; }
    /// <summary>
    /// Código HTTP que respondió el destino.
    /// </summary>
    public int? ResponseCode { get; set; }
    /// <summary>
    /// Inicio de la respuesta del destino, para diagnosticar.
    /// </summary>
    public string Response { get; set; }
    /// <summary>
    /// Webhook al que se envía.
    /// </summary>
    public Webhook Webhook { get; set; }
}