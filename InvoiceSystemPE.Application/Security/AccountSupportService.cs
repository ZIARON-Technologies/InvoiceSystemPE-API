using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Operaciones de soporte de ZIARON sobre una cuenta de usuario, para cuando la persona no puede recuperarla sola
/// (perdió su teléfono y sus códigos, o es dueña de la cuenta y no hay otro administrador). Hoy se ejecutan desde la
/// línea de comandos del servidor (<c>support reset-access</c>), después de verificar la identidad según el
/// procedimiento de <c>docs/SOPORTE-RECUPERACION.md</c>; más adelante, desde el panel interno con MFA y auditoría.
/// </summary>
public sealed class AccountSupportService(
    IUserRepository userRepository,
    IAccountSecurityRepository accountSecurityRepository,
    IPasswordHasher hasher,
    ISecurityNotifier notices,
    TimeProvider clock) : IAccountSupportService
{
    /// <summary>Largo máximo de la referencia del ticket que se guarda en la auditoría.</summary>
    private const int MaxTicket = 40;

    /// <summary>
    /// Genera una contraseña temporal nueva, desactiva la verificación en dos pasos, quita bloqueos y cierra todas las
    /// sesiones de la cuenta. Registra quién lo pidió y el número de ticket en la auditoría.
    /// </summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="ticket">Número de ticket o referencia del pedido (sin datos personales).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal (se entrega a la persona por un canal seguro y la cambia al entrar).</returns>
    public async Task<ApiResponse<ResetAccess>> ResetAccessAsync(string email, string ticket, CancellationToken cancellationToken = default)
    {
        var reference = TextHelper.Clean(ticket);
        if (reference is null || reference.Length > MaxTicket || reference.Any(c => c is '"' or '\\' || char.IsControl(c)))
        {
            return ApiResponse<ResetAccess>.Invalid("ticket", AppResponseMessages.ValidationDetails.SupportTicket(MaxTicket), AppResponseCodes.Messages.ValidationDetails.SupportTicket);
        }

        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is null)
        {
            return ApiResponse<ResetAccess>.NotFound(AppResponseMessages.BusinessErrors.NotFound017, AppResponseCodes.Messages.BusinessErrors.NotFound017);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var result = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active)
            {
                return ApiResponse<ResetAccess>.Conflict(AppResponseMessages.BusinessErrors.Conflict029, AppResponseCodes.Messages.BusinessErrors.Conflict029);
            }

            var temporaryPassword = TemporaryPasswords.Generate();
            var verificationHad = user.MfaEnabled;
            Reset(user, hasher.Generate(temporaryPassword));
            await accountSecurityRepository.DeleteRecoveryCodesAsync(user.Id, cancellationToken);
            await accountSecurityRepository.InvalidateChallengesAsync(user.Id, now, cancellationToken);
            await accountSecurityRepository.InvalidateCodesAsync(user.Id, VerificationCodePurpose.PasswordRecovery, now, cancellationToken);
            await userRepository.RevokeTokensAsync(user.Id, now, RevocationReason.Security, cancellationToken: cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);
            await notices.RegisterAsync(user, AuditActions.ResetAccess, now, $"{{\"source\":\"support\",\"ticket\":\"{reference}\"}}", cancellationToken);

            return ApiResponse<ResetAccess>.Ok(new ResetAccess(temporaryPassword, verificationHad));
        }, cancellationToken);

        if (result.Status)
        {
            await notices.NotifyAsync(user, SecurityNoticeType.ResetAccess, now, cancellationToken);
        }

        return result;
    }

    /// <summary>Contraseña temporal nueva, sin verificación en dos pasos ni bloqueos.</summary>
    /// <param name="user">Cuenta a restablecer.</param>
    /// <param name="temporaryPasswordHash">Hash de la contraseña temporal.</param>
    internal static void Reset(AppUser user, string temporaryPasswordHash)
    {
        user.PasswordHash = temporaryPasswordHash;
        user.MustChangePassword = true;
        user.FailedAttempts = 0;
        user.ConsecutiveLocks = 0;
        user.LastFailedAttemptAt = null;
        user.BlockedUntil = null;
        user.PasswordRecoveryTokenHash = null;
        user.PasswordRecoveryTokenExpiresAt = null;
        user.MfaEnabled = false;
        user.ProtectedTotpSecret = null;
        user.ProtectedPendingTotpSecret = null;
        user.PendingTotpExpiresAt = null;
        user.LastAcceptedTotpInterval = null;
    }
}