using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Entrega y reintenta los webhooks pendientes de todas las empresas.</summary>
public sealed class WebhooksJob(IServiceScopeFactory scopes, ILogger<WebhooksJob> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo);
        do
        {
            try
            {
                using var alcance = scopes.CreateScope();
                alcance.ServiceProvider.GetRequiredService<EmpresaActual>().QuitarFiltro();
                await alcance.ServiceProvider.GetRequiredService<IProcesadorWebhooks>().ProcesarPendientesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "WebhooksJob: error al procesar entregas.");
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}