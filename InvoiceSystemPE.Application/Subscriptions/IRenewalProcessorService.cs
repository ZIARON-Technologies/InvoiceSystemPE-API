
namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Evalúa un lote acotado de renovaciones para el entorno de prueba.</summary>
public interface IRenewalProcessorService
{
    /// <summary>Recorre candidatos con cursor y no reenvía intentos tomados o ambiguos.</summary>
    Task<RenewalBatchResult> ProcessBatchAsync(long cursor, CancellationToken cancellationToken = default);
}