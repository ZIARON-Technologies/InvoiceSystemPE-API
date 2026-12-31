using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>
/// Alertas por correo para los administradores de cada empresa. Hoy: certificado digital por vencer (a 30, 7 y 1 día
/// y el mismo día), porque sin certificado vigente no se puede emitir. Cada aviso sale una sola vez por empresa y día
/// (queda en la auditoría), aunque el proceso corra varias veces.
/// </summary>
public sealed class EmailAlertsService(
    IPanelRepository panelRepository,
    IAuditLog audit,
    IEmailService email,
    TimeProvider clock,
    ILogger<EmailAlertsService> logger) : IEmailAlertsService
{
    /// <summary>Días antes del vencimiento en que se avisa.</summary>
    private static readonly int[] NoticeDays = [30, 7, 1, 0];

    /// <summary>Ruta de la pantalla del certificado en la aplicación.</summary>
    private const string CertificatePath = "/settings/certificate";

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
        var companies = await panelRepository.ExpiringCertificatesAsync(todayStartUtc, todayStartUtc.AddDays(NoticeDays.Max() + 1), cancellationToken);
        var sentItems = 0;
        foreach (var company in companies)
        {
            var days = DateOnly.FromDateTime(company.CertificateExpiresAt + PeruTime.DifferenceUtc).DayNumber - today.DayNumber;
            var action = $"alerta.certificado-{days}d";
            if (!NoticeDays.Contains(days) || company.Admins.Count == 0
                || await audit.ExistsAsync(company.CompanyId, action, todayStartUtc, cancellationToken))
            {
                continue;
            }

            var unit = days == 1 ? AppResponseMessages.NotificationEmail.Day : AppResponseMessages.NotificationEmail.Days;
            var message = days == 0
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.CertificateExpiresToday, company.LegalName)
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.CertificateExpiresIn, company.LegalName, days, unit);
            foreach (var (destination, name) in company.Admins)
            {
                try
                {
                    await email.SendAsync(new AlertEmail(destination, name, AppResponseMessages.NotificationEmail.CertificateTitle, message, CertificatePath), cancellationToken);
                    sentItems++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message017, company.CompanyId);
                }
            }

            await audit.RegisterAsync(new AuditLog
            {
                AccountId = company.AccountId,
                CompanyId = company.CompanyId,
                Action = action,
                Entity = nameof(CompanyCredential),
                Date = clock.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }

        return sentItems;
    }
}