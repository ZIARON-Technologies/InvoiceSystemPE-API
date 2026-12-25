using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Envía las alertas por correo: certificado digital por vencer (a los administradores de cada empresa) y plan por
/// vencer (a los propietarios de la cuenta). Corre al iniciar y luego cada <c>Alertas:HorasEntreRevisiones</c> horas;
/// cada alerta sale una sola vez por día. Sin medio de correo configurado no hace nada.
/// </summary>
public class AlertasCorreoJob(IServiceScopeFactory scopes, IConfiguration configuration, IRegistroEventosTecnicos eventos, ILogger<AlertasCorreoJob> logger) : BackgroundService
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
            using var ciclo = CicloTrabajo.Iniciar("alertas");
            try
            {
                using var scope = scopes.CreateScope();
                var enviados = await scope.ServiceProvider.GetRequiredService<IAlertasCorreoService>().EnviarPendientesAsync(stoppingToken);
                enviados += await scope.ServiceProvider.GetRequiredService<IAvisosRenovacionService>().EnviarPendientesAsync(stoppingToken);
                if (enviados > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(AppResponseMessages.TechnicalLogs.Message040, enviados);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ciclo.Fallo(eventos, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message041);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}