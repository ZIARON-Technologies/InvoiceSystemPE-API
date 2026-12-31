namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Procesa de forma segura las entregas pendientes de integraciones externas.</summary>
public interface IWebhookProcessor
{
    /// <summary>Entrega los webhooks pendientes y reprograma los que fallan.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al procesar el lote.</returns>
    Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default);
}