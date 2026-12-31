using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Registra los eventos de seguridad de una cuenta en la auditoría y, si corresponde, avisa por correo a su dueño.
/// Un correo que no sale nunca interrumpe la operación que lo originó.
/// </summary>
public sealed class SecurityNotifier(IAuditLog audit, IEmailService email, ICurrentClient client, ILogger<SecurityNotifier> logger) : ISecurityNotifier
{
    /// <summary>Registra el evento en la auditoría (sin avisar por correo).</summary>
    /// <param name="user">Dueño de la cuenta.</param>
    /// <param name="action">Código de <see cref="AuditActions"/>.</param>
    /// <param name="now">Momento del evento (UTC).</param>
    /// <param name="detail">Detalle JSON sin secretos ni datos personales (opcional).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar el registro.</returns>
    public Task RegisterAsync(AppUser user, string action, DateTime now, string detail = null, CancellationToken cancellationToken = default)
    {
        return audit.RegisterAsync(new AuditLog
        {
            UserId = user.Id,
            Action = action,
            Entity = nameof(AppUser),
            EntityId = user.PublicId.ToString(),
            Detail = detail,
            Date = now
        }, cancellationToken);
    }

    /// <summary>Registra el evento y avisa por correo al dueño de la cuenta.</summary>
    /// <param name="user">Dueño de la cuenta.</param>
    /// <param name="type">Qué cambió.</param>
    /// <param name="now">Momento del evento (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al registrar y entregar el aviso.</returns>
    public async Task NotifyAsync(AppUser user, SecurityNoticeType type, DateTime now, CancellationToken cancellationToken = default)
    {
        await RegisterAsync(user, Action(type), now, cancellationToken: cancellationToken);
        if (!email.Available)
        {
            return;
        }

        try
        {
            await email.SendAsync(new SecurityNoticeEmail(user.Email, user.Names, type, now, client.Ip, client.Browser) { Language = user.LanguageCode }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message006, type, user.PublicId);
        }
    }

    /// <summary>Código de auditoría de cada aviso.</summary>
    /// <param name="type">Tipo de aviso.</param>
    /// <returns>El código de <see cref="AuditActions"/>.</returns>
    public static string Action(SecurityNoticeType type)
    {
        return type switch
        {
            SecurityNoticeType.ActivatedStepTwoVerification => AuditActions.ActivatedVerification,
            SecurityNoticeType.DeactivatedStepTwoVerification => AuditActions.DeactivatedVerification,
            SecurityNoticeType.NewRecoveryCodes => AuditActions.NewCodes,
            SecurityNoticeType.CredentialChanged => AuditActions.CredentialChanged,
            SecurityNoticeType.BlockedAccount => AuditActions.BlockedAccount,
            SecurityNoticeType.SessionNewStart => AuditActions.NewTeamSession,
            SecurityNoticeType.PhoneVerified => AuditActions.PhoneVerified,
            SecurityNoticeType.ResetAccess => AuditActions.ResetAccess,
            SecurityNoticeType.EmailConfirmed => AuditActions.EmailConfirmed,
            _ => AuditActions.AccountPrefix + "change"
        };
    }
}