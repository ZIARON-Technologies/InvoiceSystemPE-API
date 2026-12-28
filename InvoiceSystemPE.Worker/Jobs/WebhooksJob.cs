using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Entrega y reintenta los webhooks pendientes de todas las empresas.</summary>
public sealed class WebhooksJob(IServiceScopeFactory scopes, IRegistroEventosTecnicos eventos, ILogger<WebhooksJob> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo);
        do
        {
            using var ciclo = CicloTrabajo.Iniciar("webhooks");
            try
            {
                using var alcance = scopes.CreateScope();
                alcance.ServiceProvider.GetRequiredService<IControlEmpresaActual>().QuitarFiltro();
                await alcance.ServiceProvider.GetRequiredService<IProcesadorWebhooks>().ProcesarPendientesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ciclo.Fallo(eventos, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message050);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}