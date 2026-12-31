using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>
/// Guarda en lotes los eventos técnicos encolados. Si la base no responde, descarta el lote (lo cuenta en la métrica y
/// deja una línea en el log con el tipo del error) y sigue: nunca reintenta en bucle ni detiene el proceso.
/// </summary>
public sealed class TechnicalEventRecorder(ITechnicalEventReader queue, ObservabilityOptions options, IServiceScopeFactory scopes, ILogger<TechnicalEventRecorder> logger) : BackgroundService
{
    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<TechnicalEvent>(options.BatchSize);
        try
        {
            while (await queue.Reader.WaitToReadAsync(stoppingToken))
            {
                while (batch.Count < options.BatchSize && queue.Reader.TryRead(out var eventItem))
                {
                    batch.Add(eventItem);
                }

                await SaveAsync(batch, stoppingToken);
                batch.Clear();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Al cerrar, lo que quedó en la cola se pierde: es telemetría de mejor esfuerzo.
        }
    }

    /// <summary>
    /// Guarda un lote en un alcance propio; ante cualquier error lo descarta.
    /// </summary>
    /// <param name="batch">Eventos a guardar.</param>
    /// <param name="cancellationToken">Cancela la escritura.</param>
    /// <returns>Una tarea que representa la operación asíncrona.</returns>
    private async Task SaveAsync(List<TechnicalEvent> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Set<TechnicalEvent>().AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SystemTelemetry.DiscardedTechnicalEvents.Add(batch.Count);
            // La excepción de almacenamiento puede contener datos sensibles.
#pragma warning disable S6667
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message024, batch.Count, ex.GetType().Name);
#pragma warning restore S6667
        }
    }
}