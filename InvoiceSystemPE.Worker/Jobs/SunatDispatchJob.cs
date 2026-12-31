using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using System.Diagnostics;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Envía a SUNAT los comprobantes pendientes y reintenta los que tuvieron un error temporal, con espera creciente
/// (<see cref="IssuanceOptions.MinutesBetweenAttempts"/>). Recorre todas las empresas.
/// <para>
/// Cada comprobante se envía en su propio alcance de inyección de dependencias (su propio contexto de datos): si
/// uno falla o choca con la API, no afecta a los demás. La API y el Worker nunca envían el mismo comprobante a la
/// vez: <see cref="IDocumentSubmitter"/> lo "toma" con control de concurrencia antes de enviarlo.
/// </para>
/// En la Etapa 3 también consultará los tickets del resumen diario y de las comunicaciones de baja.
/// </summary>
public class SunatDispatchJob(IServiceScopeFactory scopes, IssuanceOptions options, TimeProvider clock, ITechnicalEventLog events, ILogger<SunatDispatchJob> logger) : BackgroundService
{

    /// <summary>
    /// Almacena el estado asociado a Intervalo.
    /// </summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message046, Interval);
        }

        using var timer = new PeriodicTimer(Interval);
        do
        {
            using var cycle = WorkCycle.Start("sunat");
            var start = Stopwatch.GetTimestamp();
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                cycle.Failure(events, ex);
                // Un error inesperado (por ejemplo, la base de datos caída) no detiene el proceso: se reintenta en la siguiente vuelta.
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message047);
            }
            finally
            {
                SystemTelemetry.SunatCycleDuration.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>
    /// Una vuelta: busca los comprobantes por enviar y los envía uno por uno.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        List<Guid> pendingItems;
        using (var scope = CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
            pendingItems = await repository.ListBySendAsync(clock.GetUtcNow().UtcDateTime, Math.Max(1, options.WorkerBatch), cancellationToken);
        }

        if (pendingItems.Count > 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(AppResponseMessages.TechnicalLogs.Message048, pendingItems.Count);
            }
            foreach (var publicId in pendingItems)
            {
                using var scope = CreateScope();
                try
                {
                    await scope.ServiceProvider.GetRequiredService<IDocumentSubmitter>().SendAsync(publicId, cancellationToken: cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message049, publicId);
                }
            }
        }

        // RA y RC devuelven ticket; el mismo proceso los envía y consulta hasta que SUNAT resuelva el lote.
        using var batchScope = CreateScope();
        await batchScope.ServiceProvider.GetRequiredService<ISunatBatchProcessor>().ProcessPendingAsync(cancellationToken);
    }

    /// <summary>
    /// Alcance nuevo sin filtro de empresa: el Worker trabaja con todas.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private IServiceScope CreateScope()
    {
        var scope = scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().RemoveFilter();

        return scope;
    }
}