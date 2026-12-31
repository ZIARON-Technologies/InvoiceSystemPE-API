using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Implementación de <see cref="IWebhookRepository"/> con Entity Framework Core.
/// </summary>
public sealed class WebhooksRepository(AppDbContext db) : IWebhookRepository
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Webhook>> ListAsync(CancellationToken cancellationToken = default)
    {
        return db.Webhooks.AsNoTracking().OrderBy(x => x.CreatedAt).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Webhook> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Webhooks.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Registra un webhook nuevo (se guarda con SaveChanges).
    /// </summary>
    /// <param name="webhook">Webhook que se agrega.</param>
    public void Add(Webhook webhook)
    {
        db.Webhooks.Add(webhook);
    }

    /// <summary>
    /// Webhooks activos de la empresa suscritos al evento.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="eventItem">Nombre del evento.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los webhooks.</returns>
    public Task<List<Webhook>> ActiveForEventAsync(int companyId, string eventItem, CancellationToken cancellationToken = default)
    {
        return db.Webhooks.Where(x => x.CompanyId == companyId && x.Active && x.Events.Contains(eventItem)).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Registra una entrega pendiente (se guarda con SaveChanges).
    /// </summary>
    /// <param name="delivery">Entrega que se agrega.</param>
    public void AddDelivery(WebhookDelivery delivery)
    {
        db.DeliveriesWebhooks.Add(delivery);
    }

    /// <summary>
    /// Elimina un webhook con sus entregas (se guarda con SaveChanges).
    /// </summary>
    /// <param name="webhook">Webhook que se elimina.</param>
    public void Delete(Webhook webhook)
    {
        db.Webhooks.Remove(webhook);
    }

    /// <summary>Últimas entregas de un webhook de la empresa activa, de la más reciente a la más antigua.</summary>
    public Task<List<WebhookDelivery>> RecentAsync(long webhookId, int max, CancellationToken cancellationToken = default)
    {
        return db.DeliveriesWebhooks.AsNoTracking().Where(x => x.WebhookId == webhookId).OrderByDescending(x => x.Id).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>Entregas pendientes o por reintentar cuyo momento ya llegó (sin filtro de empresa, para el Worker).</summary>
    public Task<List<WebhookDelivery>> PendingAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default)
    {
        return db.DeliveriesWebhooks.IgnoreQueryFilters().Include(x => x.Webhook)
            .Where(x => x.Webhook.Active
                && (x.Status == Common.Enums.WebhookDeliveryStatus.Pending || x.Status == Common.Enums.WebhookDeliveryStatus.Retrying)
                && (x.NextAttemptAt == null || x.NextAttemptAt <= nowUtc))
            .OrderBy(x => x.Id).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}