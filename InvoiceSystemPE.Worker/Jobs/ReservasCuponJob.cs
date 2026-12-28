using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Libera cada hora las reservas de cupón vencidas sin pago, para devolver su cupo.</summary>
public sealed class ReservasCuponJob(IServiceScopeFactory scopes, IRegistroEventosTecnicos eventos, ILogger<ReservasCuponJob> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            using var ciclo = CicloTrabajo.Iniciar("reservas-cupon");
            try
            {
                using var scope = scopes.CreateScope();
                var liberadas = await scope.ServiceProvider.GetRequiredService<IReservasCuponService>().LiberarVencidasAsync(stoppingToken);
                if (liberadas > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(AppResponseMessages.TechnicalLogs.Message052, liberadas);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ciclo.Fallo(eventos, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message053);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}