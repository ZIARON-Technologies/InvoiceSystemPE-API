using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class WebhooksRepository(AppDbContext db) : IRepositorioWebhooks
{
    public Task<List<Webhook>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return db.Webhooks.AsNoTracking().OrderBy(x => x.CreadoEl).ToListAsync(cancellationToken);
    }

    public Task<Webhook> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Webhooks.FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
    }

    public void Agregar(Webhook webhook)
    {
        db.Webhooks.Add(webhook);
    }

    public Task<List<Webhook>> ActivosParaEventoAsync(int empresaId, string evento, CancellationToken cancellationToken = default)
    {
        return db.Webhooks.Where(x => x.EmpresaId == empresaId && x.Activo && x.Eventos.Contains(evento)).ToListAsync(cancellationToken);
    }

    public void AgregarEntrega(WebhookEntrega entrega)
    {
        db.WebhooksEntregas.Add(entrega);
    }

    public void Eliminar(Webhook webhook)
    {
        db.Webhooks.Remove(webhook);
    }

    public Task<List<WebhookEntrega>> RecientesAsync(long webhookId, int maximo, CancellationToken cancellationToken = default)
    {
        return db.WebhooksEntregas.AsNoTracking().Where(x => x.WebhookId == webhookId).OrderByDescending(x => x.Id).Take(maximo).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<WebhookEntrega>> PendientesAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default)
    {
        return db.WebhooksEntregas.IgnoreQueryFilters().Include(x => x.Webhook)
            .Where(x => x.Webhook.Activo
                && (x.Estado == Common.Enums.EstadoEntregaWebhook.Pendiente || x.Estado == Common.Enums.EstadoEntregaWebhook.Reintentando)
                && (x.ProximoIntento == null || x.ProximoIntento <= ahoraUtc))
            .OrderBy(x => x.Id).Take(maximo).ToListAsync(cancellationToken);
    }

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}