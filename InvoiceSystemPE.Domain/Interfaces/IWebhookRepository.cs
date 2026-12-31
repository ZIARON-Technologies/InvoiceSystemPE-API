using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de suscripciones y entregas de webhooks aisladas por empresa.</summary>
public interface IWebhookRepository
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Webhook>> ListAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Webhook> GetAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Registra un webhook nuevo (se guarda con SaveChanges).
    /// </summary>
    /// <param name="webhook">Webhook que se agrega.</param>
    void Add(Webhook webhook);
    /// <summary>
    /// Webhooks activos de la empresa suscritos al evento.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="eventItem">Nombre del evento.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los webhooks.</returns>
    Task<List<Webhook>> ActiveForEventAsync(int companyId, string eventItem, CancellationToken cancellationToken = default);
    /// <summary>
    /// Registra una entrega pendiente (se guarda con SaveChanges).
    /// </summary>
    /// <param name="delivery">Entrega que se agrega.</param>
    void AddDelivery(WebhookDelivery delivery);
    /// <summary>
    /// Elimina un webhook con sus entregas (se guarda con SaveChanges).
    /// </summary>
    /// <param name="webhook">Webhook que se elimina.</param>
    void Delete(Webhook webhook);
    /// <summary>Últimas entregas de un webhook de la empresa activa, de la más reciente a la más antigua.</summary>
    Task<List<WebhookDelivery>> RecentAsync(long webhookId, int max, CancellationToken cancellationToken = default);

    /// <summary>Entregas pendientes o por reintentar cuyo momento ya llegó (sin filtro de empresa, para el Worker).</summary>
    Task<List<WebhookDelivery>> PendingAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default);
    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}