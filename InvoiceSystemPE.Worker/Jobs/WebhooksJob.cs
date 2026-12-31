using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Entrega y reintenta los webhooks pendientes de todas las empresas.</summary>
public sealed class WebhooksJob(IServiceScopeFactory scopes, ITechnicalEventLog events, ILogger<WebhooksJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Ciclo del proceso en segundo plano: procesa lo pendiente cada cierto intervalo hasta que se detiene el Worker.
    /// </summary>
    /// <param name="stoppingToken">Se activa cuando el Worker se detiene.</param>
    /// <returns>Una tarea que termina al detenerse.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            using var cycle = WorkCycle.Start("webhooks");
            try
            {
                using var scope = scopes.CreateScope();
                scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().RemoveFilter();
                await scope.ServiceProvider.GetRequiredService<IWebhookProcessor>().ProcessPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                cycle.Failure(events, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message050);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}