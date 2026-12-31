using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Avisos por correo a los propietarios cuando el período pagado de su plan está por terminar (a 7, 3 y 1 día y el
/// mismo día). No avisa si ya hay un período siguiente contratado. Cada aviso sale una sola vez por cuenta y día
/// (queda en la auditoría), aunque el proceso corra varias veces. No cobra ni renueva nada.
/// </summary>
public sealed class RenewalNoticeService(
    IRenewalNoticeRepository renewalNoticeRepository,
    IEmailService email,
    TimeProvider clock,
    ILogger<RenewalNoticeService> logger) : IRenewalNoticeService
{
    /// <summary>Días antes del fin del período en que se avisa.</summary>
    public static readonly IReadOnlyList<int> NoticeDays = [7, 3, 1, 0];

    /// <summary>Ruta de la pantalla del plan en la aplicación.</summary>
    private const string PlanPath = "/settings/plan";

    /// <summary>Revisa y envía las alertas que correspondan hoy.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántos correos se enviaron.</returns>
    public async Task<int> SendPendingAsync(CancellationToken cancellationToken = default)
    {
        if (!email.Available)
        {
            return 0;
        }

        var today = PeruTime.Today(clock);
        var todayStartUtc = today.ToDateTime(TimeOnly.MinValue) - PeruTime.DifferenceUtc;
        var subscriptions = await renewalNoticeRepository.ExpiringAsync(todayStartUtc, todayStartUtc.AddDays(NoticeDays.Max() + 1), cancellationToken);
        var sentItems = 0;
        foreach (var subscription in subscriptions)
        {
            var days = DateOnly.FromDateTime(subscription.Expires + PeruTime.DifferenceUtc).DayNumber - today.DayNumber;
            var action = $"alerta.renovacion-{days}d";
            if (!NoticeDays.Contains(days) || subscription.Owners.Count == 0
                || await renewalNoticeRepository.RegisteredNoticeAsync(subscription.AccountId, action, todayStartUtc, cancellationToken))
            {
                continue;
            }

            var unit = days == 1 ? AppResponseMessages.NotificationEmail.Day : AppResponseMessages.NotificationEmail.Days;
            var message = days == 0
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.RenewalExpiresToday, subscription.PlanName)
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.RenewalExpiresIn, subscription.PlanName, days, unit);
            foreach (var (destination, name) in subscription.Owners)
            {
                try
                {
                    await email.SendAsync(new AlertEmail(destination, name, AppResponseMessages.NotificationEmail.RenewalTitle, message, PlanPath), cancellationToken);
                    sentItems++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message051, subscription.AccountId);
                }
            }

            await renewalNoticeRepository.RegisterNoticeAsync(subscription.AccountId, action, clock.GetUtcNow().UtcDateTime, cancellationToken);
        }

        return sentItems;
    }
}