using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Ejecuta renovaciones exclusivamente de prueba cuando se habilita expresamente.</summary>
public sealed class TestRenewalsJob(IServiceScopeFactory scopes, AutomaticRenewalOptions options, ITechnicalEventLog events, ILogger<TestRenewalsJob> logger) : BackgroundService
{
    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            return;
        }

        if (options.IntervalSeconds is < 5 or > 86400 || options.AdvanceHours is < 1 or > 744 || options.BatchSize is < 1 or > 100)
        {
            logger.LogError(AppResponseMessages.TechnicalLogs.Message043);
            return;
        }

        var cursor = 0L;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.IntervalSeconds));
        do
        {
            using var cycle = WorkCycle.Start("renovaciones");
            try
            {
                using var scope = scopes.CreateScope();
                var result = await scope.ServiceProvider.GetRequiredService<IRenewalProcessorService>().ProcessBatchAsync(cursor, stoppingToken);
                cursor = result.Cursor;
                if (result.Evaluated > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(AppResponseMessages.TechnicalLogs.Message044, result.Evaluated, result.Verified, result.Pending, result.Errors);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                cycle.Failure(events, ex);
                // No se registran excepciones que puedan contener referencias de pago o datos personales.
#pragma warning disable S6667
                logger.LogError(AppResponseMessages.TechnicalLogs.Message045);
#pragma warning restore S6667
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}