using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.MyProfile;

/// <summary>
/// "Mi perfil": datos de la persona que usa el sistema y cambio de contraseña. Los datos que van en los
/// comprobantes son de la empresa y del cliente, no del usuario: por eso aquí no se pide DNI ni dirección.
/// </summary>
public sealed class MyProfileService(IUserRepository userRepository, IAccountSecurityRepository accountSecurityRepository, IPasswordHasher hasher, IPasswordHistoryService passwordHistory, ISecurityNotifier notices, ITextRepository texts, TimeProvider clock) : IMyProfileService
{

    /// <summary>
    /// Define el valor constante NotFound.
    /// </summary>
    private const string NotFound = AppResponseMessages.SharedErrors.UserNotFound;

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<UserProfile>> GetAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);

        return user is null ? ApiResponse<UserProfile>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound) : ApiResponse<UserProfile>.Ok(Map(user), AppResponseMessages.EndpointOperations.MyProfileGet, AppResponseCodes.Messages.EndpointOperations.MyProfileGet);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<UserProfile>> UpdateAsync(Guid userPublicId, ProfileData data, CancellationToken cancellationToken = default)
    {
        var names = TextHelper.Clean(data.Names);
        var paternalSurname = TextHelper.Clean(data.PaternalSurname);
        var maternalSurname = TextHelper.Clean(data.MaternalSurname);
        var phone = TextHelper.Clean(data.Phone);

        var errors = new ValidationErrors();
        if (names is null)
        {
            errors.SetError("names", AppResponseMessages.BusinessErrors.Validation059, AppResponseCodes.Messages.BusinessErrors.Validation059);
        }
        else
        {
            if (names.Length > AccountRules.MaxName)
            {
                errors.SetError("names", AppResponseMessages.Dynamic.MaximumCharacters(AccountRules.MaxName), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
        AccountRules.ValidateSurnames(errors, paternalSurname, maternalSurname, AppResponseMessages.ValidationFragments.YourPossessive);
        if (phone is not null && !TextHelper.IsValidPhone(phone))
        {
            errors.SetError("phone", AppResponseMessages.BusinessErrors.Validation060, AppResponseCodes.Messages.BusinessErrors.Validation060);
        }

        var language = string.IsNullOrWhiteSpace(data.Language)
            ? null
            : LanguageCodes.Match(data.Language, (await texts.GetLanguagesAsync(cancellationToken)).Select(l => l.Code));
        if (!string.IsNullOrWhiteSpace(data.Language) && language is null)
        {
            errors.SetError("language", AppResponseMessages.BusinessErrors.Validation143, AppResponseCodes.Messages.BusinessErrors.Validation143);
        }

        if (errors.Count > 0)
        {
            return ApiResponse<UserProfile>.Invalid(errors);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<UserProfile>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        user.Names = names;
        user.PaternalSurname = paternalSurname;
        user.MaternalSurname = maternalSurname;
        if (!string.Equals(PhoneHelper.ToE164(user.Phone), PhoneHelper.ToE164(phone), StringComparison.Ordinal))
        {
            // Un celular distinto hay que volver a verificarlo.
            user.PhoneVerified = false;
        }

        user.Phone = phone;
        user.LanguageCode = language ?? user.LanguageCode;
        await userRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse<UserProfile>.Ok(Map(user), AppResponseMessages.EndpointOperations.MyProfileUpdate, AppResponseCodes.Messages.EndpointOperations.MyProfileUpdate);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="change">Valor de entrada 'change'.</param>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> ChangePasswordAsync(Guid userPublicId, PasswordChange change, string refreshToken, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<bool>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var (Message, Code) = AccountRules.ValidatePasswordWithCode(change.NewPassword);
        if (Message is { } error)
        {
            return ApiResponse<bool>.Invalid("newPassword", error, Code);
        }

        if (change.NewPassword == change.CurrentPassword)
        {
            return ApiResponse<bool>.Invalid("newPassword", AppResponseMessages.BusinessErrors.Validation061, AppResponseCodes.Messages.BusinessErrors.Validation061);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var result = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active || !hasher.Verify(user.PasswordHash, change.CurrentPassword ?? string.Empty))
            {
                return ApiResponse<bool>.Invalid("currentPassword", AppResponseMessages.BusinessErrors.Validation062, AppResponseCodes.Messages.BusinessErrors.Validation062);
            }

            // Con la contraseña actual ya comprobada: la nueva tampoco puede ser una de las anteriores.
            if (await passwordHistory.WasUsedAsync(user, change.NewPassword, cancellationToken))
            {
                return ApiResponse<bool>.Invalid("newPassword", AppResponseMessages.BusinessErrors.Validation141, AppResponseCodes.Messages.BusinessErrors.Validation141);
            }

            await passwordHistory.ReplaceAsync(user, change.NewPassword, now, cancellationToken);
            user.MustChangePassword = false;
            user.FailedAttempts = 0;
            user.ConsecutiveLocks = 0;
            user.LastFailedAttemptAt = null;
            user.BlockedUntil = null;
            user.PasswordRecoveryTokenHash = null;
            user.PasswordRecoveryTokenExpiresAt = null;
            await accountSecurityRepository.InvalidateCodesAsync(user.Id, VerificationCodePurpose.PasswordRecovery, now, cancellationToken);
            await accountSecurityRepository.InvalidateChallengesAsync(user.Id, now, cancellationToken);

            // Cierra las sesiones de otros navegadores; la de este se mantiene.
            var current = string.IsNullOrWhiteSpace(refreshToken) ? null : await userRepository.GetTokenAsync(RefreshTokens.Hash(refreshToken), cancellationToken);
            await userRepository.RevokeTokensAsync(user.Id, now, RevocationReason.PasswordChange, current?.UserId == user.Id ? current.Id : null, cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);

        if (result.Status)
        {
            await notices.NotifyAsync(user, SecurityNoticeType.CredentialChanged, now, cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="u">Valor de entrada 'u'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static UserProfile Map(AppUser u)
    {
        return new(u.PublicId, u.Names, u.PaternalSurname, u.MaternalSurname, u.Email, u.Phone, u.EmailConfirmed, u.CreatedAt, u.LastAccess, u.LanguageCode);
    }
}