using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Envía las alertas por correo: certificado digital por vencer (a los administradores de cada empresa) y plan por
/// vencer (a los propietarios de la cuenta). Corre al iniciar y luego cada <c>Alerts:HoursBetweenReviews</c> horas;
/// cada alerta sale una sola vez por día. Sin medio de correo configurado no hace nada.
/// </summary>
public class EmailAlertsJob(IServiceScopeFactory scopes, IConfiguration configuration, ITechnicalEventLog events, ILogger<EmailAlertsJob> logger) : BackgroundService
{
    /// <summary>Horas entre revisiones por defecto.</summary>
    private const int HoursByDefault = 6;

    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hours = configuration.GetValue("Alerts:HoursBetweenReviews", HoursByDefault);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(Math.Clamp(hours, 1, 24)));
        do
        {
            using var cycle = WorkCycle.Start("alerts");
            try
            {
                using var scope = scopes.CreateScope();
                var sentItems = await scope.ServiceProvider.GetRequiredService<IEmailAlertsService>().SendPendingAsync(stoppingToken);
                sentItems += await scope.ServiceProvider.GetRequiredService<IRenewalNoticeService>().SendPendingAsync(stoppingToken);
                if (sentItems > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(AppResponseMessages.TechnicalLogs.Message040, sentItems);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                cycle.Failure(events, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message041);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}