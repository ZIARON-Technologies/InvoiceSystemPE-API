namespace InvoiceSystemPE.Worker.Jobs
{
    /// <summary>
    /// Proceso en segundo plano que, en la Etapa 3 del plan, enviará a SUNAT/OSE los
    /// comprobantes pendientes, reintentará los fallidos y consultará los tickets
    /// (resumen diario y comunicación de baja). Por ahora solo registra que está activo.
    /// </summary>
    public class SunatDispatchJob : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
        private readonly ILogger<SunatDispatchJob> _logger;

        public SunatDispatchJob(ILogger<SunatDispatchJob> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("SunatDispatchJob iniciado (intervalo: {Interval}).", Interval);

            using var timer = new PeriodicTimer(Interval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                _logger.LogDebug("SunatDispatchJob: sin tareas pendientes (pendiente de implementar).");
            }
        }
    }
}
