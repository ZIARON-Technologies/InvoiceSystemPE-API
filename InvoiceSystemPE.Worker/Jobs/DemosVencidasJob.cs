using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs
{
    /// <summary>
    /// Cada hora desactiva las demos vencidas: su visitante queda inactivo y sus sesiones se cierran. La API también lo
    /// hace al crear una demo nueva, así que funciona aunque el Worker no esté corriendo.
    /// </summary>
    public class DemosVencidasJob(IServiceScopeFactory scopes, TimeProvider reloj, ILogger<DemosVencidasJob> logger) : BackgroundService
    {
        /// <summary>Intervalo entre revisiones.</summary>
        private static readonly TimeSpan Intervalo = TimeSpan.FromHours(1);

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Intervalo);
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var cerradas = await scope.ServiceProvider.GetRequiredService<IRepositorioDemo>().DesactivarVencidasAsync(reloj.GetUtcNow().UtcDateTime, stoppingToken);
                    if (cerradas > 0)
                    {
                        logger.LogInformation("DemosVencidasJob: {Cantidad} demo(s) vencida(s) desactivada(s).", cerradas);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "DemosVencidasJob: error al revisar las demos vencidas.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}