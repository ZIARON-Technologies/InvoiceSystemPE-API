using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Common;
using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Application.Shared;

/// <summary>Resultados de autenticación y sus mensajes, sin exponer datos internos en JSON.</summary>
public sealed partial class ApiResponse<T>
{
    /// <summary>Motivo interno de una falla de autenticación.</summary>
    [JsonIgnore]
    public AuthenticationErrorKind? AuthenticationError { get; private set; }

    /// <summary>Fecha de vencimiento del bloqueo de cuenta.</summary>
    [JsonIgnore]
    public DateTime? LockedUntil { get; private set; }

    /// <summary>Desafío pendiente antes de completar el acceso.</summary>
    [JsonIgnore]
    public SecondFactorChallenge Challenge { get; private set; }

    /// <summary>Conserva el error y sus metadatos al cambiar el tipo de datos de autenticación.</summary>
    public ApiResponse<TTarget> ConvertAuthenticationFailure<TTarget>()
    {
        if (Status)
        {
            throw new InvalidOperationException(AppResponseMessages.Error.UnexpectedError);
        }

        return new ApiResponse<TTarget>(false, default, Message, ErrorCode, Metadata, MessageCode, MessageCodes)
        {
            HttpStatusCode = HttpStatusCode,
            AuthenticationError = AuthenticationError,
            LockedUntil = LockedUntil,
            FailureType = FailureType,
            FieldErrors = FieldErrors
        };
    }

    /// <summary>Genera un resultado de autenticación rechazado.</summary>
    public static ApiResponse<T> AuthenticationFailure(AuthenticationErrorKind error)
    {
        var (status, message, code, messageCode) = error switch
        {
            AuthenticationErrorKind.RegisteredEmail => (409, AppResponseMessages.Authentication.EmailAlreadyRegistered, "409", AppResponseCodes.Messages.Authentication.EmailAlreadyRegistered),
            AuthenticationErrorKind.InvalidCredentials => (401, AppResponseMessages.Authentication.InvalidCredentials, "401", AppResponseCodes.Messages.Authentication.InvalidCredentials),
            AuthenticationErrorKind.EmailWithoutConfirm => (403, AppResponseMessages.Authentication.EmailUnconfirmed, AppResponseCodes.EmailUnconfirmedError, AppResponseCodes.Messages.Authentication.EmailUnconfirmed),
            AuthenticationErrorKind.AvailableNotBackup => (409, AppResponseMessages.Authentication.PhoneBackupUnavailable, "409", AppResponseCodes.Messages.Authentication.PhoneBackupUnavailable),
            AuthenticationErrorKind.InactiveAccount => (403, AppResponseMessages.Authentication.AccountInactive, "403", AppResponseCodes.Messages.Authentication.AccountInactive),
            AuthenticationErrorKind.AllowedNotCompany => (403, AppResponseMessages.Authentication.CompanyAccessDenied, "403", AppResponseCodes.Messages.Authentication.CompanyAccessDenied),
            AuthenticationErrorKind.ReplacedSession => (401, AppResponseMessages.Authentication.SessionReplaced, AppResponseCodes.SessionReplacedError, AppResponseCodes.Messages.Authentication.SessionReplaced),
            AuthenticationErrorKind.InvalidSecondFactor => (401, AppResponseMessages.Authentication.InvalidSecondFactor, "401", AppResponseCodes.Messages.Authentication.InvalidSecondFactor),
            AuthenticationErrorKind.ExpiredChallenge => (401, AppResponseMessages.Error.VerificationExpired, AppResponseCodes.ChallengeExpired, AppResponseCodes.Messages.Error.VerificationExpired),
            _ => (401, AppResponseMessages.Authentication.SessionExpired, "401", AppResponseCodes.Messages.Authentication.SessionExpired)
        };

        return new ApiResponse<T>(false, default, message, code, messageCode: messageCode) { AuthenticationError = error, HttpStatusCode = status };
    }

    /// <summary>Devuelve los errores de validación de autenticación por campo.</summary>
    public static ApiResponse<T> AuthenticationInvalid(IReadOnlyDictionary<string, string> errors)
    {
        var response = Invalid(errors, AppResponseCodes.Messages.HttpErrors.Message001);
        response.AuthenticationError = AuthenticationErrorKind.InvalidData;
        return response;
    }

    /// <summary>Describe el campo incorrecto durante una reautenticación.</summary>
    public static ApiResponse<T> ReauthenticationInvalid(AuthenticationErrorKind error)
    {
        var isSecondFactor = error == AuthenticationErrorKind.InvalidSecondFactor;
        var response = Invalid(isSecondFactor ? "code" : "password",
            isSecondFactor ? AppResponseMessages.ControllerValidation.Message001 : AppResponseMessages.ControllerValidation.Message004,
            isSecondFactor ? AppResponseCodes.Messages.ControllerValidation.Message001 : AppResponseCodes.Messages.ControllerValidation.Message004);
        response.AuthenticationError = error;
        return response;
    }

    /// <summary>Informa que la cuenta está bloqueada temporalmente.</summary>
    public static ApiResponse<T> AuthenticationBlocked(DateTime until, bool reauthentication = false)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((until - DateTime.UtcNow).TotalMinutes));
        var message = reauthentication ? AppResponseMessages.HttpErrors.Message002 : AppResponseMessages.Authentication.AccountLocked(minutes);
        var code = reauthentication ? AppResponseCodes.Messages.HttpErrors.Message002 : AppResponseCodes.Messages.Authentication.AccountLocked;
        return new ApiResponse<T>(false, default, message, "423", messageCode: code)
        {
            AuthenticationError = AuthenticationErrorKind.BlockedAccount,
            LockedUntil = until,
            HttpStatusCode = 423
        };
    }

    /// <summary>Indica que falta completar el segundo factor antes de iniciar sesión.</summary>
    public static ApiResponse<T> AuthenticationChallenge(SecondFactorChallenge challenge)
    {
        return new ApiResponse<T>(true, default, AppResponseMessages.Authentication.SecondFactorRequired, messageCode: AppResponseCodes.Messages.Authentication.SecondFactorRequired)
        {
            Challenge = challenge,
            HttpStatusCode = 202
        };
    }
}