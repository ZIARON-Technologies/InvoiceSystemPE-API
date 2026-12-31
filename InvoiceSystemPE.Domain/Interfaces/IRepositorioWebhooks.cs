using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de suscripciones y entregas de webhooks aisladas por empresa.</summary>
public interface IRepositorioWebhooks
{
    Task<List<Webhook>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Webhook> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    void Agregar(Webhook webhook);
    Task<List<Webhook>> ActivosParaEventoAsync(int empresaId, string evento, CancellationToken cancellationToken = default);
    void AgregarEntrega(WebhookEntrega entrega);
    void Eliminar(Webhook webhook);
    /// <summary>Últimas entregas de un webhook de la empresa activa, de la más reciente a la más antigua.</summary>
    Task<List<WebhookEntrega>> RecientesAsync(long webhookId, int maximo, CancellationToken cancellationToken = default);

    /// <summary>Entregas pendientes o por reintentar cuyo momento ya llegó (sin filtro de empresa, para el Worker).</summary>
    Task<List<WebhookEntrega>> PendientesAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default);
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}