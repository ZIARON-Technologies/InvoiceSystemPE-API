using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Casos de uso de la seguridad de la cuenta: verificación en dos pasos, códigos de recuperación y sesiones.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class AccountSecurityService(
    IUserRepository userRepository,
    IAccountSecurityRepository accountSecurityRepository,
    IPasswordHasher hasher,
    ISensitiveDataProtector protector,
    IEmailService email,
    IVerificationService verification,
    IQrGenerator qr,
    ISecurityNotifier notices,
    IAuditLog audit,
    MfaOptions options,
    TimeProvider clock,
    ILogger<AccountSecurityService> logger) : IAccountSecurityService
{
    private const string NotFound = AppResponseMessages.SharedErrors.UserNotFound;
    private const string CodeField = "code";
    private const string IncorrectCode = AppResponseMessages.SharedErrors.AuthenticatorCodeInvalid;

    /// <summary>Eventos que muestra "Actividad reciente".</summary>
    private const int ActivityQuantity = 20;

    /// <summary>Estado de la protección de la cuenta.</summary>
    public async Task<ApiResponse<SecurityStatus>> GetStatusAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<SecurityStatus>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var codes = user.MfaEnabled ? (await accountSecurityRepository.GetAvailableRecoveryCodesAsync(user.Id, cancellationToken)).Count : 0;

        return ApiResponse<SecurityStatus>.Ok(new SecurityStatus(user.EmailConfirmed, email.Available, user.MfaEnabled, codes,
            !string.IsNullOrWhiteSpace(user.Phone), user.PhoneVerified, PhoneHelper.Mask(user.Phone),
            [.. Enum.GetValues<VerificationChannel>().Where(verification.IsAvailable)]), AppResponseMessages.EndpointOperations.SecurityAccountStatus, AppResponseCodes.Messages.EndpointOperations.SecurityAccountStatus);
    }

    /// <summary>Genera una clave nueva pendiente de confirmar y devuelve la URI para el QR.</summary>
    public async Task<ApiResponse<MfaSettings>> StartSettingsAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<MfaSettings>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (user.MfaEnabled)
        {
            return ApiResponse<MfaSettings>.Conflict(AppResponseMessages.BusinessErrors.Conflict001, AppResponseCodes.Messages.BusinessErrors.Conflict001);
        }

        // Cada intento genera una clave nueva: una anterior que no se confirmó deja de servir.
        var secret = Totp.CreateSecret();
        var expires = Now().AddMinutes(options.SettingsMinutes);
        user.ProtectedPendingTotpSecret = protector.Protect(secret);
        user.PendingTotpExpiresAt = expires;
        await userRepository.SaveChangesAsync(cancellationToken);

        var uri = Totp.CreateProvisioningUri(options.Issuer, user.Email, secret);
        var image = "data:image/png;base64," + Convert.ToBase64String(qr.GeneratePng(uri));

        return ApiResponse<MfaSettings>.Ok(new MfaSettings(uri, image, Group(secret), expires), AppResponseMessages.EndpointOperations.SecurityAccountStartMfa, AppResponseCodes.Messages.EndpointOperations.SecurityAccountStartMfa);
    }

    /// <summary>Activa MFA si el primer código es correcto y entrega los códigos de recuperación.</summary>
    public async Task<ApiResponse<GeneratedRecoveryCodes>> ConfirmSettingsAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<GeneratedRecoveryCodes>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (user.MfaEnabled)
        {
            return ApiResponse<GeneratedRecoveryCodes>.Conflict(AppResponseMessages.BusinessErrors.Conflict002, AppResponseCodes.Messages.BusinessErrors.Conflict002);
        }

        var now = Now();
        if (user.ProtectedPendingTotpSecret is null || user.PendingTotpExpiresAt is not { } expires || expires <= now)
        {
            return ApiResponse<GeneratedRecoveryCodes>.Conflict(AppResponseMessages.BusinessErrors.Conflict003, AppResponseCodes.Messages.BusinessErrors.Conflict003);
        }

        var secret = protector.Unprotect(user.ProtectedPendingTotpSecret);
        if (!Totp.TryValidate(secret, VerificationCodes.Normalize(request?.Code), now, null, out var interval))
        {
            return ApiResponse<GeneratedRecoveryCodes>.Invalid(CodeField, AppResponseMessages.SharedErrors.AuthenticatorCodeInvalidClock, AppResponseCodes.Messages.SharedErrors.AuthenticatorCodeInvalidClock);
        }

        user.ProtectedTotpSecret = user.ProtectedPendingTotpSecret;
        user.ProtectedPendingTotpSecret = null;
        user.PendingTotpExpiresAt = null;
        user.LastAcceptedTotpInterval = interval;
        user.MfaEnabled = true;
        var codes = await GenerateCodesAsync(user, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message007, user.PublicId);
        }
        await notices.NotifyAsync(user, SecurityNoticeType.ActivatedStepTwoVerification, Now(), cancellationToken);

        return ApiResponse<GeneratedRecoveryCodes>.Ok(codes, AppResponseMessages.EndpointOperations.SecurityAccountConfirmMfa, AppResponseCodes.Messages.EndpointOperations.SecurityAccountConfirmMfa);
    }

    /// <summary>Reemplaza los códigos de recuperación (los anteriores dejan de servir). Pide un código vigente.</summary>
    public async Task<ApiResponse<GeneratedRecoveryCodes>> RegenerateCodesAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<GeneratedRecoveryCodes>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (!user.MfaEnabled)
        {
            return ApiResponse<GeneratedRecoveryCodes>.Conflict(AppResponseMessages.BusinessErrors.Conflict004, AppResponseCodes.Messages.BusinessErrors.Conflict004);
        }

        if (!await ValidateTotpAsync(user, request?.Code, cancellationToken))
        {
            return ApiResponse<GeneratedRecoveryCodes>.Invalid(CodeField, IncorrectCode, AppResponseCodes.Messages.SharedErrors.AuthenticatorCodeInvalid);
        }

        var codes = await GenerateCodesAsync(user, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message008, user.PublicId);
        }
        await notices.NotifyAsync(user, SecurityNoticeType.NewRecoveryCodes, Now(), cancellationToken);

        return ApiResponse<GeneratedRecoveryCodes>.Ok(codes, AppResponseMessages.EndpointOperations.SecurityAccountRegenerateCodes, AppResponseCodes.Messages.EndpointOperations.SecurityAccountRegenerateCodes);
    }

    /// <summary>Desactiva MFA tras comprobar la contraseña y un código.</summary>
    public async Task<ApiResponse<bool>> DeactivateAsync(Guid userPublicId, RequestDeactivateMfa request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<bool>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var result = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active || !user.MfaEnabled)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict005, AppResponseCodes.Messages.BusinessErrors.Conflict005);
            }

            if (!hasher.Verify(user.PasswordHash, request?.CurrentPassword ?? string.Empty))
            {
                return ApiResponse<bool>.Invalid("currentPassword", AppResponseMessages.BusinessErrors.Validation004, AppResponseCodes.Messages.BusinessErrors.Validation004);
            }

            var validCode = RecoveryCodes.HasFormat(request?.Code)
                ? await UseRecoveryCodeAsync(user, request.Code, cancellationToken)
                : await ValidateTotpAsync(user, request?.Code, cancellationToken);
            if (!validCode)
            {
                return ApiResponse<bool>.Invalid(CodeField, AppResponseMessages.BusinessErrors.Validation005, AppResponseCodes.Messages.BusinessErrors.Validation005);
            }

            user.MfaEnabled = false;
            user.ProtectedTotpSecret = null;
            user.ProtectedPendingTotpSecret = null;
            user.PendingTotpExpiresAt = null;
            user.LastAcceptedTotpInterval = null;
            await accountSecurityRepository.DeleteRecoveryCodesAsync(user.Id, cancellationToken);
            await accountSecurityRepository.InvalidateChallengesAsync(user.Id, Now(), cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);

        if (result.Status)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message009, user.PublicId);
            await notices.NotifyAsync(user, SecurityNoticeType.DeactivatedStepTwoVerification, Now(), cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// Pide al proveedor enviar un código al celular del perfil por el canal elegido. 409 si no hay proveedor para ese
    /// canal o el celular ya está verificado; 400 si el perfil no tiene un celular válido.
    /// </summary>
    public async Task<ApiResponse<ResponseDestination>> SendPhoneCodeAsync(Guid userPublicId, PhoneCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<ResponseDestination>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (user.PhoneVerified)
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict006, AppResponseCodes.Messages.BusinessErrors.Conflict006);
        }

        if (PhoneHelper.ToE164(user.Phone) is not { } destination)
        {
            return ApiResponse<ResponseDestination>.Invalid("phone", AppResponseMessages.BusinessErrors.Validation006, AppResponseCodes.Messages.BusinessErrors.Validation006);
        }

        var channel = request?.Channel ?? VerificationChannel.Sms;
        if (!Enum.IsDefined(channel) || !verification.IsAvailable(channel))
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict007, AppResponseCodes.Messages.BusinessErrors.Conflict007);
        }

        if (!await verification.SendCodeAsync(destination, channel, cancellationToken))
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict008, AppResponseCodes.Messages.BusinessErrors.Conflict008);
        }

        return ApiResponse<ResponseDestination>.Ok(new ResponseDestination(PhoneHelper.Mask(user.Phone)), AppResponseMessages.EndpointOperations.SecurityAccountSendCodePhone, AppResponseCodes.Messages.EndpointOperations.SecurityAccountSendCodePhone);
    }

    /// <summary>Verifica el celular con el código recibido.</summary>
    public async Task<ApiResponse<bool>> VerifyPhoneAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<bool>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (PhoneHelper.ToE164(user.Phone) is not { } destination)
        {
            return ApiResponse<bool>.Invalid("phone", AppResponseMessages.BusinessErrors.Validation007, AppResponseCodes.Messages.BusinessErrors.Validation007);
        }

        var code = VerificationCodes.Normalize(request?.Code);
        if (code.Length != 6 || !await verification.CheckCodeAsync(destination, code, cancellationToken))
        {
            return ApiResponse<bool>.Invalid(CodeField, AppResponseMessages.BusinessErrors.Validation008, AppResponseCodes.Messages.BusinessErrors.Validation008);
        }

        user.PhoneVerified = true;
        await userRepository.SaveChangesAsync(cancellationToken);
        await notices.NotifyAsync(user, SecurityNoticeType.PhoneVerified, Now(), cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>Últimos eventos de seguridad de la cuenta (inicios de sesión, intentos fallidos, cambios).</summary>
    public async Task<ApiResponse<IReadOnlyList<SecurityEvent>>> ActivityAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<IReadOnlyList<SecurityEvent>>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var events = await audit.RecentAsync(user.Id, AuditActions.AccountPrefix, ActivityQuantity, cancellationToken);

        return ApiResponse<IReadOnlyList<SecurityEvent>>.Ok([.. events.Select(e => new SecurityEvent(e.Action, Describe(e), e.Date, e.Ip, IsAlert(e.Action)))], AppResponseMessages.EndpointOperations.SecurityAccountActivity, AppResponseCodes.Messages.EndpointOperations.SecurityAccountActivity);
    }

    /// <summary>Texto claro de cada evento de seguridad.</summary>
    private static string Describe(AuditLog eventItem)
    {
        return eventItem.Action switch
        {
            AuditActions.StartedSession => AppResponseMessages.SecurityActivity.SignedIn,
            AuditActions.NewTeamSession => AppResponseMessages.SecurityActivity.NewDevice,
            AuditActions.FailedAttempt => eventItem.Detail?.Contains("code", StringComparison.Ordinal) == true
                ? AppResponseMessages.SecurityActivity.IncorrectCode
                : AppResponseMessages.SecurityActivity.IncorrectCredential,
            AuditActions.BlockedAccount => AppResponseMessages.SecurityActivity.AccountLocked,
            AuditActions.CredentialChanged => AppResponseMessages.SecurityActivity.CredentialChanged,
            AuditActions.EmailConfirmed => AppResponseMessages.SecurityActivity.EmailConfirmed,
            AuditActions.ActivatedVerification => AppResponseMessages.SecurityActivity.MfaEnabled,
            AuditActions.DeactivatedVerification => AppResponseMessages.SecurityActivity.MfaDisabled,
            AuditActions.NewCodes => AppResponseMessages.SecurityActivity.RecoveryCodesCreated,
            AuditActions.Reauthentication => AppResponseMessages.SecurityActivity.Reauthenticated,
            AuditActions.PhoneVerified => AppResponseMessages.SecurityActivity.PhoneVerified,
            AuditActions.ResetAccess => AppResponseMessages.SecurityActivity.AccessRestored,
            _ => AppResponseMessages.SecurityActivity.SecurityChange
        };
    }

    private static bool IsAlert(string action)
    {
        return action is AuditActions.FailedAttempt or AuditActions.BlockedAccount or AuditActions.NewTeamSession
            or AuditActions.DeactivatedVerification or AuditActions.ResetAccess;
    }

    /// <summary>Valida un TOTP del secreto activo y registra el intervalo para que no se pueda reutilizar.</summary>
    private async Task<bool> ValidateTotpAsync(AppUser user, string code, CancellationToken cancellationToken)
    {
        if (user.ProtectedTotpSecret is null)
        {
            return false;
        }

        var secret = protector.Unprotect(user.ProtectedTotpSecret);
        if (!Totp.TryValidate(secret, VerificationCodes.Normalize(code), Now(), user.LastAcceptedTotpInterval, out var interval))
        {
            return false;
        }

        return await userRepository.ConsumeTotpIntervalAsync(user, interval, cancellationToken);
    }

    /// <summary>Marca como usado un código de recuperación del usuario, si coincide.</summary>
    private async Task<bool> UseRecoveryCodeAsync(AppUser user, string code, CancellationToken cancellationToken)
    {
        var hash = RecoveryCodes.Hash(code);
        return await accountSecurityRepository.ConsumeRecoveryCodeAsync(user.Id, hash, Now(), cancellationToken);
    }

    private async Task<GeneratedRecoveryCodes> GenerateCodesAsync(AppUser user, CancellationToken cancellationToken)
    {
        var codes = RecoveryCodes.Generate(options.RecoveryCodeCount);
        await accountSecurityRepository.ReplaceRecoveryCodesAsync(user.Id, codes.Select(RecoveryCodes.Hash), cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        return new GeneratedRecoveryCodes(codes);
    }

    /// <summary>La clave Base32 en grupos de cuatro letras (más fácil de copiar a mano).</summary>
    private static string Group(string secret)
    {
        return string.Join(' ', Enumerable.Range(0, (secret.Length + 3) / 4).Select(i => secret.Substring(i * 4, Math.Min(4, secret.Length - i * 4))));
    }

    private DateTime Now()
    {
        return clock.GetUtcNow().UtcDateTime;
    }
}