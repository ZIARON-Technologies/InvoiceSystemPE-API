using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>Libera cada hora las reservas de cupón vencidas sin pago, para devolver su cupo.</summary>
public sealed class CouponReservationJob(IServiceScopeFactory scopes, ITechnicalEventLog events, ILogger<CouponReservationJob> logger) : BackgroundService
{
    /// <param name="stoppingToken">Valor de entrada 'stoppingToken'.</param>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            using var cycle = WorkCycle.Start("coupon-reservations");
            try
            {
                using var scope = scopes.CreateScope();
                var releasedItems = await scope.ServiceProvider.GetRequiredService<ICouponReservationService>().ReleaseExpiredAsync(stoppingToken);
                if (releasedItems > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(AppResponseMessages.TechnicalLogs.Message052, releasedItems);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                cycle.Failure(events, ex);
                logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message053);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}