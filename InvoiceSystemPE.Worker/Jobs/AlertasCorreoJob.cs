using InvoiceSystemPE.Application.Panel;

namespace InvoiceSystemPE.Worker.Jobs
{
    /// <summary>
    /// Envía las alertas por correo a los administradores (hoy: certificado digital por vencer). Corre al iniciar y
    /// luego cada <c>Alertas:HorasEntreRevisiones</c> horas; cada alerta sale una sola vez por empresa y día. Sin medio
    /// de correo configurado no hace nada.
    /// </summary>
    public class AlertasCorreoJob(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<AlertasCorreoJob> logger) : BackgroundService
    {
        /// <summary>Horas entre revisiones por defecto.</summary>
        private const int HorasPorDefecto = 6;

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var horas = configuration.GetValue("Alertas:HorasEntreRevisiones", HorasPorDefecto);
            using var timer = new PeriodicTimer(TimeSpan.FromHours(Math.Clamp(horas, 1, 24)));
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var enviados = await scope.ServiceProvider.GetRequiredService<IAlertasCorreoService>().EnviarPendientesAsync(stoppingToken);
                    if (enviados > 0)
                    {
                        logger.LogInformation("AlertasCorreoJob: {Cantidad} alerta(s) enviada(s).", enviados);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "AlertasCorreoJob: error al revisar las alertas.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}