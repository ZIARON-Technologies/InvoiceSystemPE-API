using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Reintenta GRE pendientes de todas las empresas mediante el servicio REST de SUNAT.</summary>
public sealed class DespatchAdviceJob(IServiceScopeFactory scopes, TimeProvider clock, ITechnicalEventLog events, ILogger<DespatchAdviceJob> logger) : BackgroundService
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
            using var cycle = WorkCycle.Start("gre");
            try
            {
                using var scope = scopes.CreateScope();
                scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().RemoveFilter();
                var repository = scope.ServiceProvider.GetRequiredService<IDespatchAdviceRepository>();
                var pendingItems = await repository.ListBySendAsync(clock.GetUtcNow().UtcDateTime, 20, stoppingToken);
                foreach (var despatchAdvice in pendingItems)
                {
                    await scope.ServiceProvider.GetRequiredService<IDespatchAdviceService>().SendAsync(despatchAdvice, stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                cycle.Failure(events, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message042);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}