using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Security;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Registro, inicio y cierre de sesión, renovación y cambio de empresa.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class AuthenticationService(
    IUserRepository userRepository,
    IPasswordHasher hasher,
    ITokenIssuer issuer,
    IEmailService serviceEmail,
    ISecurityNotifier notices,
    IVerificationService verification,
    IAccountSecurityRepository accountSecurityRepository,
    ISensitiveDataProtector protector,
    EmailOptions emailOptions,
    MfaOptions mfaOptions,
    AccountSecurityOptions accountSecurity,
    UserSessionOptions options,
    TestOptions testOptions,
    ISubscriptionRepository subscriptionRepository,
    IPermissionCatalogRepository permissionCatalog,
    IPasswordHistoryService passwordHistory,
    TimeProvider clock,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    /// <summary>Resultado de restablecer la contraseña con enlace o código.</summary>
    private enum ResetResult
    {
        /// <summary>La contraseña se cambió.</summary>
        Changed,

        /// <summary>El enlace o el código no sirven (vencido, usado o incorrecto).</summary>
        InvalidCredential,

        /// <summary>La contraseña nueva ya se usó; el enlace o el código siguen sirviendo.</summary>
        RepeatedPassword
    }

    /// <summary>
    /// Límite máximo de empresas que se muestran durante la selección de empresa activa.
    /// </summary>
    private const int MaxTop = 50;

    /// <summary>Inicia sesión con datos listos para responder y el token de refresco reservado para la cookie.</summary>
    public async Task<ApiResponse<object>> PublicSignInAsync(SignInCommand request, SessionClient client, CancellationToken cancellationToken = default)
    {
        return PrepareSession(await SignInAsync(request, client, cancellationToken));
    }

    /// <summary>Completa el segundo factor y prepara la respuesta de sesión.</summary>
    public async Task<ApiResponse<object>> VerifyPublicSecondFactorAsync(SecondFactorCommand request, SessionClient client, CancellationToken cancellationToken = default)
    {
        return PrepareSession(await VerifySecondFactorAsync(request, client, cancellationToken));
    }

    /// <summary>Renueva la sesión y prepara la respuesta pública.</summary>
    public async Task<ApiResponse<object>> RenewPublicAsync(string refreshToken, SessionClient client, CancellationToken cancellationToken = default)
    {
        return PrepareSession(await RenewAsync(refreshToken, client, cancellationToken));
    }

    /// <summary>Cambia la empresa y prepara la respuesta pública.</summary>
    public async Task<ApiResponse<object>> ChangePublicCompanyAsync(string refreshToken, Guid companyPublicId, SessionClient client, CancellationToken cancellationToken = default)
    {
        return PrepareSession(await ChangeCompanyAsync(refreshToken, companyPublicId, client, cancellationToken));
    }

    private static ApiResponse<object> PrepareSession(ApiResponse<Session> result)
    {
        if (!result.Status)
        {
            return result.ConvertAuthenticationFailure<object>();
        }

        if (result.Challenge is { } challenge)
        {
            var data = new SecondFactorChallengeData(true, challenge.Challenge, challenge.Expires, challenge.MaskedPhone, challenge.PhoneChannels ?? []);
            return new ApiResponse<object>(true, data, result.Message, messageCode: result.MessageCode) { HttpStatusCode = 202 };
        }

        var session = result.Value ?? throw new InvalidOperationException(AppResponseMessages.Error.UnexpectedError);
        var response = new SessionData(session.AccessToken, session.AccessTokenExpires, session.User, session.Company, session.CompaniesTotal)
        {
            RefreshToken = session.RefreshToken,
            RefreshTokenExpires = session.RefreshTokenExpires
        };
        return ApiResponse<object>.Ok(response, result.Message, result.MessageCode);
    }

    /// <summary>
    /// Registra una cuenta, crea su suscripción de prueba y envía al correo un código de 6 dígitos para confirmarlo.
    /// </summary>
    /// <remarks>
    /// Con <see cref="EmailOptions.RequiresConfirmation"/>, la cuenta no puede iniciar sesión hasta confirmar el correo
    /// con ese código (<c>confirmar-correo/codigo</c>); el enlace queda como alternativa (<c>reenviar-confirmacion</c>).
    /// </remarks>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<object>> RegisterAsync(SignUpCommand request, CancellationToken cancellationToken = default)
    {
        var email = AccountRules.NormalizeEmail(request.Email);
        var errors = AccountRules.ValidateRecord(request, email);
        if (errors.Count > 0)
        {
            return ApiResponse<object>.AuthenticationInvalid(errors);
        }

        if (await userRepository.ExistsEmailAsync(email, cancellationToken))
        {
            return ApiResponse<object>.AuthenticationFailure(AuthenticationErrorKind.RegisteredEmail);
        }

        var names = request.Names.Trim();
        var paternalSurname = request.PaternalSurname.Trim();
        var maternalSurname = request.MaternalSurname.Trim();
        var user = new AppUser
        {
            Email = email,
            Names = names,
            PaternalSurname = paternalSurname,
            MaternalSurname = maternalSurname,
            PasswordHash = hasher.Generate(request.Password),
            // Se confirma con el código que se envía al terminar el registro.
            EmailConfirmed = false,
            LastAccess = Now()
        };
        // La cuenta se crea con el plan de prueba y sus límites iniciales, antes de persistirla junto con el usuario.
        var roleTemplates = await permissionCatalog.GetRoleTemplatesAsync(user.LanguageCode, cancellationToken);
        var account = await TestAccount.CreateAsync(user, testOptions, subscriptionRepository, roleTemplates, clock, cancellationToken);

        await userRepository.RegisterAsync(user, account, cancellationToken);
        try
        {
            await SendCodeAsync(user, VerificationCodePurpose.EmailConfirmation, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // La cuenta ya existe: si el proveedor de correo falla, el registro no se pierde y la persona pide otro
            // código desde la pantalla de confirmación.
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message055, user.PublicId);
            }
        }
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message001, user.PublicId);
        }

        return ApiResponse<object>.Ok(null, AppResponseMessages.Success.AccountRegistered, AppResponseCodes.Messages.Success.AccountRegistered);
    }

    /// <summary>
    /// Valida las credenciales y abre una sesión para el usuario.
    /// </summary>
    /// <remarks>
    /// Con <see cref="UserSessionOptions.UniqueSession"/>, cierra las sesiones que el usuario tenga abiertas en otros
    /// navegadores. Si tiene una sola empresa, entra con ella; si tiene varias, la sesión empieza sin empresa y el
    /// frontend le pide elegir (así no trabaja por error en la empresa equivocada).
    /// </remarks>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Session>> SignInAsync(SignInCommand request, SessionClient client, CancellationToken cancellationToken = default)
    {
        var email = AccountRules.NormalizeEmail(request.Email);
        var user = email.Length == 0 ? null : await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            // Mismo trabajo que con un usuario real, para no revelar por el tiempo de respuesta si el correo existe.
            hasher.Verify(PaddingHash.Value, request.Password ?? string.Empty);
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.InvalidCredentials);
        }

        var now = Now();
        if (user.BlockedUntil > now)
        {
            return ApiResponse<Session>.AuthenticationBlocked(user.BlockedUntil.Value);
        }

        if (!hasher.Verify(user.PasswordHash, request.Password ?? string.Empty))
        {
            return await RegisterFailureAsync(user, now, AuthenticationErrorKind.InvalidCredentials, cancellationToken);
        }

        if (!user.Active)
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.InactiveAccount);
        }

        if (emailOptions.RequiresConfirmation && !user.EmailConfirmed)
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.EmailWithoutConfirm);
        }

        if (user.MfaEnabled)
        {
            // La contraseña es correcta, pero todavía no se abre sesión ni se reinician los intentos fallidos: el
            // navegador recibe solo un desafío temporal y debe presentar el código del segundo factor.
            var challenge = new MfaChallenge { UserId = user.Id, User = user, Expires = now.AddMinutes(mfaOptions.ChallengeMinutes) };
            await accountSecurityRepository.AddChallengeAsync(challenge, now, cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);
            var channels = BackupChannels(user);
            return ApiResponse<Session>.AuthenticationChallenge(new SecondFactorChallenge(challenge.PublicId, challenge.Expires,
                channels.Count > 0 ? PhoneHelper.Mask(user.Phone) : null, channels));
        }

        return ApiResponse<Session>.Ok(await CompleteStartAsync(user, now, client, cancellationToken), AppResponseMessages.Success.Login, AppResponseCodes.Messages.Success.Login);
    }

    /// <summary>
    /// Segundo paso del inicio de sesión con MFA: valida el código de la aplicación (o un código de recuperación)
    /// contra el desafío que entregó <see cref="SignInAsync"/> y, si es correcto, abre la sesión.
    /// </summary>
    public async Task<ApiResponse<Session>> VerifySecondFactorAsync(SecondFactorCommand request, SessionClient client, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var challenge = request?.Challenge is { } id && id != Guid.Empty ? await accountSecurityRepository.GetChallengeAsync(id, cancellationToken) : null;
        if (challenge is null || challenge.ConsumedAt is not null || challenge.Expires <= now || challenge.Attempts >= mfaOptions.ChallengeAttempts)
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.ExpiredChallenge);
        }

        var user = challenge.User;
        if (!user.Active || !user.MfaEnabled)
        {
            challenge.ConsumedAt = now;
            await userRepository.SaveChangesAsync(cancellationToken);
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.ExpiredChallenge);
        }

        if (user.BlockedUntil > now)
        {
            return ApiResponse<Session>.AuthenticationBlocked(user.BlockedUntil.Value);
        }

        var isRecovery = RecoveryCodes.HasFormat(request.Code);
        var valid = isRecovery
            ? await accountSecurityRepository.ConsumeChallengeYCodeAsync(challenge, RecoveryCodes.Hash(request.Code), now, mfaOptions.ChallengeAttempts, cancellationToken)
            : await ValidateTotpAsync(user, request.Code, now, cancellationToken);
        if (!valid && !isRecovery && challenge.SentPhoneCode && PhoneHelper.ToE164(user.Phone) is { } destination)
        {
            // Respaldo: el código que el proveedor envió al celular verificado.
            valid = await verification.CheckCodeAsync(destination, VerificationCodes.Normalize(request.Code), cancellationToken);
        }

        if (!valid)
        {
            // Cada código incorrecto consume un intento del desafío y cuenta para el bloqueo progresivo de la cuenta.
            if (!await accountSecurityRepository.RegisterChallengeFailureAsync(challenge, now, mfaOptions.ChallengeAttempts, cancellationToken))
            {
                return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.ExpiredChallenge);
            }

            return await RegisterFailureAsync(user, now, AuthenticationErrorKind.InvalidSecondFactor, cancellationToken);
        }

        if (!isRecovery && !await accountSecurityRepository.ConsumeChallengeAsync(challenge, now, mfaOptions.ChallengeAttempts, cancellationToken))
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.ExpiredChallenge);
        }
        return ApiResponse<Session>.Ok(await CompleteStartAsync(user, now, client, cancellationToken), AppResponseMessages.Success.Login, AppResponseCodes.Messages.Success.Login);
    }

    /// <summary>
    /// Durante el segundo paso, envía un código de respaldo al celular verificado (una vez por desafío). Después, el
    /// segundo paso también acepta ese código.
    /// </summary>
    /// <param name="request">Desafío y canal.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió, o el motivo del rechazo.</returns>
    public async Task<ApiResponse<ResponseDestination>> SendChallengePhoneCodeAsync(ChallengePhoneCodeCommand request, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var challenge = request?.Challenge is { } id && id != Guid.Empty ? await accountSecurityRepository.GetChallengeAsync(id, cancellationToken) : null;
        if (challenge is null || challenge.ConsumedAt is not null || challenge.Expires <= now || challenge.Attempts >= mfaOptions.ChallengeAttempts
            || challenge.SentPhoneCode)
        {
            // Un solo envío por desafío: para pedir otro hay que volver a iniciar sesión.
            return ApiResponse<ResponseDestination>.AuthenticationFailure(AuthenticationErrorKind.ExpiredChallenge);
        }

        var user = challenge.User;
        if (!BackupChannels(user).Contains(request.Channel) || PhoneHelper.ToE164(user.Phone) is not { } destination
            || !await verification.SendCodeAsync(destination, request.Channel, cancellationToken))
        {
            return ApiResponse<ResponseDestination>.AuthenticationFailure(AuthenticationErrorKind.AvailableNotBackup);
        }

        challenge.SentPhoneCode = true;
        await userRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse<ResponseDestination>.Ok(new ResponseDestination(PhoneHelper.Mask(user.Phone)), AppResponseMessages.Authentication.PhoneCodeRequested, AppResponseCodes.Messages.Authentication.PhoneCodeRequested);
    }

    /// <summary>Envía por correo un código de seis dígitos para restablecer la contraseña. Responde igual exista o no el correo.</summary>
    public async Task<ApiResponse<object>> RequestRecoveryCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is { Active: true })
        {
            await SendCodeAsync(user, VerificationCodePurpose.PasswordRecovery, cancellationToken);
        }

        return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
    }

    /// <summary>
    /// Envía un código de 6 dígitos para confirmar el correo (alternativa al enlace). No revela si el correo existe y
    /// respeta el límite de correos por hora de la cuenta.
    /// </summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al procesar el pedido.</returns>
    public async Task<ApiResponse<object>> RequestConfirmationCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is { Active: true, EmailConfirmed: false })
        {
            await SendCodeAsync(user, VerificationCodePurpose.EmailConfirmation, cancellationToken);
        }

        return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
    }

    /// <summary>Confirma el correo con el código recibido.</summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="code">Código de 6 dígitos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Correcto, o error en el campo <c>codigo</c> con un mensaje neutro.</returns>
    public async Task<ApiResponse<bool>> ConfirmEmailWithCodeAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is { EmailConfirmed: true })
        {
            // Ya estaba confirmado: no hay nada que hacer (y no se revela nada distinto de un código correcto).
            return ApiResponse<bool>.Ok(true);
        }

        if (user is null)
        {
            await CheckCodeAsync(null, VerificationCodePurpose.EmailConfirmation, code, now, cancellationToken);
            return ApiResponse<bool>.Invalid("code", IncorrectCode, AppResponseCodes.Messages.SharedErrors.VerificationCodeExpired);
        }

        var confirmed = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (user.EmailConfirmed)
            {
                return true;
            }

            if (!await CheckCodeAsync(user, VerificationCodePurpose.EmailConfirmation, code, Now(), cancellationToken))
            {
                return false;
            }

            await MarkConfirmedEmailAsync(user, Now(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!confirmed)
        {
            return ApiResponse<bool>.Invalid("code", IncorrectCode, AppResponseCodes.Messages.SharedErrors.VerificationCodeExpired);
        }

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Vuelve a pedir la contraseña (y el código, si tiene verificación en dos pasos) antes de una acción crítica.
    /// Devuelve un token de acceso de la misma sesión y empresa que marca la hora de la reautenticación; los fallos
    /// suman al bloqueo progresivo.
    /// </summary>
    /// <param name="userPublicId">Usuario de la sesión.</param>
    /// <param name="session">Identificador de la sesión (claim <c>sid</c>).</param>
    /// <param name="companyPublicId">Empresa activa de la sesión, si tiene.</param>
    /// <param name="request">Contraseña y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token de acceso nuevo o el motivo del rechazo.</returns>
    public async Task<ApiResponse<ReauthenticatedToken>> ReauthenticateAsync(Guid userPublicId, Guid session, Guid? companyPublicId, ReauthenticationRequest request, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true })
        {
            return ApiResponse<ReauthenticatedToken>.AuthenticationFailure(AuthenticationErrorKind.InvalidSession);
        }

        if (user.BlockedUntil > now)
        {
            return ApiResponse<ReauthenticatedToken>.AuthenticationBlocked(user.BlockedUntil.Value, reauthentication: true);
        }

        if (!hasher.Verify(user.PasswordHash, request?.Password ?? string.Empty))
        {
            return MapReauthenticationFailure(await RegisterFailureAsync(user, now, AuthenticationErrorKind.InvalidCredentials, cancellationToken));
        }

        if (user.MfaEnabled)
        {
            var code = request?.Code;
            var valid = !string.IsNullOrWhiteSpace(code)
                && (RecoveryCodes.HasFormat(code)
                    ? await UseRecoveryCodeAsync(user, code, now, cancellationToken)
                    : await ValidateTotpAsync(user, code, now, cancellationToken));
            if (!valid)
            {
                return MapReauthenticationFailure(await RegisterFailureAsync(user, now, AuthenticationErrorKind.InvalidSecondFactor, cancellationToken));
            }
        }

        var company = companyPublicId is { } id ? await userRepository.GetAccessAsync(user.Id, id, cancellationToken) : null;
        RestartLockStatus(user);
        await userRepository.SaveChangesAsync(cancellationToken);
        await notices.RegisterAsync(user, AuditActions.Reauthentication, now, cancellationToken: cancellationToken);

        var token = issuer.Issue(user, company, session, now);
        return ApiResponse<ReauthenticatedToken>.Ok(new ReauthenticatedToken(token.Token, token.Expires), AppResponseMessages.EndpointOperations.SecurityAccountReauthenticate, AppResponseCodes.Messages.EndpointOperations.SecurityAccountReauthenticate);
    }

    /// <summary>Mensaje único para cualquier código de correo incorrecto, vencido o inexistente.</summary>
    private const string IncorrectCode = AppResponseMessages.SharedErrors.VerificationCodeExpired;

    /// <summary>
    /// Indica si el sistema puede enviar correos (hay proveedor configurado). Es un dato general, igual para todos: no
    /// revela si un correo tiene cuenta. La pantalla de recuperar contraseña lo usa para avisar cuando no llegarán.
    /// </summary>
    public bool ActiveEmail => serviceEmail.Available;

    /// <summary>Restablece la contraseña con el código enviado por correo (alternativa al enlace).</summary>
    public async Task<ApiResponse<bool>> ResetPasswordWithCodeAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        var (Message, Code) = AccountRules.ValidatePasswordWithCode(newPassword);
        if (Message is { } passwordError)
        {
            return ApiResponse<bool>.Invalid("newPassword", passwordError, Code);
        }

        var now = Now();
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is null)
        {
            await CheckCodeAsync(null, VerificationCodePurpose.PasswordRecovery, code, now, cancellationToken);
            return ApiResponse<bool>.Invalid("code", IncorrectCode, AppResponseCodes.Messages.SharedErrors.VerificationCodeExpired);
        }

        var result = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!await CheckCodeAsync(user, VerificationCodePurpose.PasswordRecovery, code, Now(), cancellationToken))
            {
                return ResetResult.InvalidCredential;
            }

            // Solo después de comprobar el código: sin él, nadie puede averiguar qué contraseñas usó la cuenta. Si se
            // rechaza, no se guarda nada y el mismo código sirve para elegir otra.
            if (await passwordHistory.WasUsedAsync(user, newPassword, cancellationToken))
            {
                return ResetResult.RepeatedPassword;
            }

            await ChangeRecoveredPasswordAsync(user, newPassword, Now(), cancellationToken);
            return ResetResult.Changed;
        }, cancellationToken);
        if (result == ResetResult.RepeatedPassword)
        {
            return ApiResponse<bool>.Invalid("newPassword", AppResponseMessages.BusinessErrors.Validation141, AppResponseCodes.Messages.BusinessErrors.Validation141);
        }

        if (result != ResetResult.Changed)
        {
            return ApiResponse<bool>.Invalid("code", IncorrectCode, AppResponseCodes.Messages.SharedErrors.VerificationCodeExpired);
        }

        await notices.NotifyAsync(user, SecurityNoticeType.CredentialChanged, Now(), cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Renueva una sesión válida y rota su token de refresco.
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Session>> RenewAsync(string refreshToken, SessionClient client, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || await userRepository.GetTokenAsync(RefreshTokens.Hash(refreshToken), cancellationToken) is not { } observed)
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.InvalidSession);
        }

        return await userRepository.RunWithLockAsync(observed.User, async () =>
        {
            await userRepository.ReloadTokenAsync(observed, cancellationToken);
            var (previous, error) = await ValidateTokenAsync(refreshToken, cancellationToken);
            if (previous is null)
            {
                return ApiResponse<Session>.AuthenticationFailure(error);
            }

            var company = previous.CompanyId is { } companyId ? await userRepository.GetAccessAsync(previous.UserId, companyId, cancellationToken) : null;
            previous.Revoke(Now(), RevocationReason.Renewal);
            return ApiResponse<Session>.Ok(await OpenSessionAsync(previous.User, company, previous.Session, client, cancellationToken), AppResponseMessages.Success.SessionRenewed, AppResponseCodes.Messages.Success.SessionRenewed);
        }, cancellationToken);
    }

    /// <summary>
    /// Revoca el token de refresco recibido para cerrar la sesión actual.
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SignOutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var token = await userRepository.GetTokenAsync(RefreshTokens.Hash(refreshToken), cancellationToken);
        if (token is not null)
        {
            await userRepository.RunWithLockAsync(token.User, async () =>
            {
                await userRepository.ReloadTokenAsync(token, cancellationToken);
                if (token.Expires > Now())
                {
                    await userRepository.RevokeSessionAsync(token.UserId, token.Session, Now(), cancellationToken);
                    await userRepository.SaveChangesAsync(cancellationToken);
                }

                return true;
            }, cancellationToken);
        }
    }

    /// <summary>
    /// Cambia la empresa activa después de comprobar el acceso vigente del usuario.
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="companyPublicId">Valor de entrada 'companyPublicId'.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Session>> ChangeCompanyAsync(string refreshToken, Guid companyPublicId, SessionClient client, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || await userRepository.GetTokenAsync(RefreshTokens.Hash(refreshToken), cancellationToken) is not { } observed)
        {
            return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.InvalidSession);
        }

        return await userRepository.RunWithLockAsync(observed.User, async () =>
        {
            await userRepository.ReloadTokenAsync(observed, cancellationToken);
            var (previous, error) = await ValidateTokenAsync(refreshToken, cancellationToken);
            if (previous is null)
            {
                return ApiResponse<Session>.AuthenticationFailure(error);
            }

            var company = await userRepository.GetAccessAsync(previous.UserId, companyPublicId, cancellationToken);
            if (company is null)
            {
                return ApiResponse<Session>.AuthenticationFailure(AuthenticationErrorKind.AllowedNotCompany);
            }

            previous.Revoke(Now(), RevocationReason.Renewal);
            return ApiResponse<Session>.Ok(await OpenSessionAsync(previous.User, company, previous.Session, client, cancellationToken), AppResponseMessages.Operations.CompanyChanged, AppResponseCodes.Messages.Operations.CompanyChanged);
        }, cancellationToken);
    }

    /// <summary>
    /// Busca las empresas a las que tiene acceso un usuario para permitir seleccionar la empresa activa.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyPageResponse>> SearchCompaniesAsync(Guid userPublicId, string text, int top, int page = 1, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true })
        {
            return ApiResponse<CompanyPageResponse>.Ok(new CompanyPageResponse([], 0), AppResponseMessages.Operations.CompaniesListed, AppResponseCodes.Messages.Operations.CompaniesListed);
        }

        top = Math.Clamp(top, 1, MaxTop);
        var skip = (Math.Max(page, 1) - 1) * top;

        var companyPage = await userRepository.SearchCompaniesAsync(user.Id, text?.Trim(), top, skip, cancellationToken);
        var result = new CompanyPageResponse([.. companyPage.Items.Select(e => new CompanyResponse(e.PublicId, e.Ruc, e.LegalName, e.Role))], companyPage.Total);
        return ApiResponse<CompanyPageResponse>.Ok(result, AppResponseMessages.Operations.CompaniesListed, AppResponseCodes.Messages.Operations.CompaniesListed);
    }

    /// <summary>
    /// Registra una solicitud de recuperación sin revelar si el correo existe.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<object>> RequestRecoveryAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is not { Active: true } || !CanSendEmail(user, Now()))
        {
            return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
        }

        var token = SingleUseTokens.Generate();
        user.PasswordRecoveryTokenHash = SingleUseTokens.Hash(token);
        user.PasswordRecoveryTokenExpiresAt = Now().AddMinutes(emailOptions.RecoveryValidityMinutes);
        await userRepository.SaveChangesAsync(cancellationToken);
        await serviceEmail.SendAsync(new PasswordResetEmail(user.Email, user.Names, token, emailOptions.RecoveryValidityMinutes) { Language = user.LanguageCode }, cancellationToken);

        return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
    }

    /// <summary>Solicita otro enlace de confirmación sin revelar si la cuenta existe o ya está confirmada.</summary>
    public async Task<ApiResponse<object>> RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(AccountRules.NormalizeEmail(email), cancellationToken);
        if (user is not { Active: true, EmailConfirmed: false } || !CanSendEmail(user, Now()))
        {
            return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
        }

        var token = SingleUseTokens.Generate();
        user.EmailConfirmationTokenHash = SingleUseTokens.Hash(token);
        user.EmailConfirmationTokenExpiresAt = Now().AddMinutes(emailOptions.TokenValidityMinutes);
        await userRepository.SaveChangesAsync(cancellationToken);
        await serviceEmail.SendAsync(new ConfirmationEmail(user.Email, user.Names, token, emailOptions.TokenValidityMinutes) { Language = user.LanguageCode }, cancellationToken);

        return ApiResponse<object>.Ok(null, AppResponseMessages.Authentication.EmailInstructionsRequested, AppResponseCodes.Messages.Authentication.EmailInstructionsRequested);
    }

    /// <summary>Confirma una dirección de correo usando un enlace de un solo uso.</summary>
    public async Task<ApiResponse<bool>> ConfirmEmailAsync(string token, CancellationToken cancellationToken = default)
    {
        var user = await SearchConfirmationTokenAsync(token, cancellationToken);
        if (user is null)
        {
            return ApiResponse<bool>.Invalid("token", AppResponseMessages.BusinessErrors.Validation001, AppResponseCodes.Messages.BusinessErrors.Validation001);
        }

        var confirmed = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active || user.EmailConfirmationTokenHash != SingleUseTokens.Hash(token) || user.EmailConfirmationTokenExpiresAt is not { } expires || expires <= Now())
            {
                return false;
            }

            await MarkConfirmedEmailAsync(user, Now(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!confirmed)
        {
            return ApiResponse<bool>.Invalid("token", AppResponseMessages.BusinessErrors.Validation001, AppResponseCodes.Messages.BusinessErrors.Validation001);
        }

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>Restablece la contraseña usando un enlace de un solo uso y cierra todas las sesiones.</summary>
    public async Task<ApiResponse<bool>> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        var (Message, Code) = AccountRules.ValidatePasswordWithCode(newPassword);
        if (Message is { } error)
        {
            return ApiResponse<bool>.Invalid("newPassword", error, Code);
        }

        var user = await SearchRecoveryTokenAsync(token, cancellationToken);
        if (user is null)
        {
            return ApiResponse<bool>.Invalid("token", AppResponseMessages.BusinessErrors.Validation002, AppResponseCodes.Messages.BusinessErrors.Validation002);
        }

        var result = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active || user.PasswordRecoveryTokenHash != SingleUseTokens.Hash(token) || user.PasswordRecoveryTokenExpiresAt is not { } expires || expires <= Now())
            {
                return ResetResult.InvalidCredential;
            }

            // Si se rechaza, no se guarda nada y el mismo enlace sirve para elegir otra.
            if (await passwordHistory.WasUsedAsync(user, newPassword, cancellationToken))
            {
                return ResetResult.RepeatedPassword;
            }

            await ChangeRecoveredPasswordAsync(user, newPassword, Now(), cancellationToken);
            return ResetResult.Changed;
        }, cancellationToken);
        if (result == ResetResult.RepeatedPassword)
        {
            return ApiResponse<bool>.Invalid("newPassword", AppResponseMessages.BusinessErrors.Validation141, AppResponseCodes.Messages.BusinessErrors.Validation141);
        }

        if (result != ResetResult.Changed)
        {
            return ApiResponse<bool>.Invalid("token", AppResponseMessages.BusinessErrors.Validation002, AppResponseCodes.Messages.BusinessErrors.Validation002);
        }

        await notices.NotifyAsync(user, SecurityNoticeType.CredentialChanged, Now(), cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>
    /// Guarda la contraseña nueva, anula enlaces y códigos de recuperación, quita el bloqueo y cierra todas las
    /// sesiones. La verificación en dos pasos se mantiene: el siguiente inicio de sesión la seguirá pidiendo.
    /// </summary>
    private async Task ChangeRecoveredPasswordAsync(AppUser user, string newPassword, DateTime now, CancellationToken cancellationToken)
    {
        await passwordHistory.ReplaceAsync(user, newPassword, now, cancellationToken);
        user.MustChangePassword = false;
        // El enlace o el código llegaron a su correo: queda confirmado (es el caso de quien acepta una invitación).
        user.EmailConfirmed = true;
        RestartLockStatus(user);
        user.PasswordRecoveryTokenHash = null;
        user.PasswordRecoveryTokenExpiresAt = null;
        await accountSecurityRepository.InvalidateCodesAsync(user.Id, VerificationCodePurpose.PasswordRecovery, now, cancellationToken);
        await accountSecurityRepository.InvalidateChallengesAsync(user.Id, now, cancellationToken);
        await userRepository.RevokeTokensAsync(user.Id, now, RevocationReason.PasswordChange, cancellationToken: cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Genera, guarda (solo su hash) y envía un código de 6 dígitos. Un código nuevo anula los anteriores del mismo
    /// propósito. No hace nada sin medio de correo o si la cuenta ya pidió demasiados correos en la última hora.
    /// </summary>
    private async Task SendCodeAsync(AppUser user, VerificationCodePurpose purpose, CancellationToken cancellationToken)
    {
        var now = Now();
        if (!CanSendEmail(user, now))
        {
            return;
        }

        var code = VerificationCodes.Generate();
        await accountSecurityRepository.InvalidateCodesAsync(user.Id, purpose, now, cancellationToken);
        accountSecurityRepository.AddCode(new VerificationCode
        {
            UserId = user.Id,
            Purpose = purpose,
            CodeHash = hasher.Generate(code),
            CreatedAt = now,
            Expires = now.AddMinutes(emailOptions.CodeValidityMinutes)
        });
        await userRepository.SaveChangesAsync(cancellationToken);
        await serviceEmail.SendAsync(new CodeEmail(user.Email, user.Names, purpose, code, emailOptions.CodeValidityMinutes) { Language = user.LanguageCode }, cancellationToken);
    }

    /// <summary>
    /// Comprueba el código vigente de un propósito: cada error suma un intento y, al llegar al máximo, el código deja de
    /// servir. Sin usuario o sin código vigente hace el mismo trabajo, para no revelar si el correo existe.
    /// </summary>
    private async Task<bool> CheckCodeAsync(AppUser user, VerificationCodePurpose purpose, string code, DateTime now, CancellationToken cancellationToken)
    {
        var pending = user is { Active: true }
            ? await accountSecurityRepository.GetCurrentCodeAsync(user.Id, purpose, now, cancellationToken)
            : null;
        if (pending is null || pending.Attempts >= emailOptions.CodeAttempts)
        {
            hasher.Verify(PaddingHash.Value, VerificationCodes.Normalize(code));
            return false;
        }

        if (!hasher.Verify(pending.CodeHash, VerificationCodes.Normalize(code)))
        {
            pending.Attempts++;
            if (pending.Attempts >= emailOptions.CodeAttempts)
            {
                pending.ConsumedAt = now;
            }

            await userRepository.SaveChangesAsync(cancellationToken);
            return false;
        }

        pending.ConsumedAt = now;
        return true;
    }

    /// <summary>
    /// Límite por cuenta de correos de enlace o código (ventana de una hora), además del límite por IP. Si se puede,
    /// cuenta el envío; el llamador guarda los cambios.
    /// </summary>
    private bool CanSendEmail(AppUser user, DateTime now)
    {
        if (!serviceEmail.Available)
        {
            return false;
        }

        if (user.EmailSubmissionsSince is not { } from || now >= from.AddHours(1))
        {
            user.EmailSubmissionsSince = now;
            user.EmailSubmissions = 0;
        }

        if (user.EmailSubmissions >= emailOptions.SubmissionsPerHour)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message002, user.PublicId);
            return false;
        }

        user.EmailSubmissions++;
        return true;
    }

    /// <summary>Marca el correo como confirmado y anula enlaces y códigos pendientes de confirmación.</summary>
    private async Task MarkConfirmedEmailAsync(AppUser user, DateTime now, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = true;
        user.EmailConfirmationTokenHash = null;
        user.EmailConfirmationTokenExpiresAt = null;
        await accountSecurityRepository.InvalidateCodesAsync(user.Id, VerificationCodePurpose.EmailConfirmation, now, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);
        await notices.RegisterAsync(user, AuditActions.EmailConfirmed, now, cancellationToken: cancellationToken);
    }

    /// <summary>Canales para enviar un código de respaldo: solo con el celular verificado y proveedor disponible.</summary>
    private List<VerificationChannel> BackupChannels(AppUser user)
    {
        return user.PhoneVerified && PhoneHelper.ToE164(user.Phone) is not null
            ? [.. Enum.GetValues<VerificationChannel>().Where(verification.IsAvailable)]
            : [];
    }

    /// <summary>Pasa un resultado de inicio de sesión fallido al tipo de la reautenticación.</summary>
    private static ApiResponse<ReauthenticatedToken> MapReauthenticationFailure(ApiResponse<Session> failure)
    {
        if (failure.LockedUntil is { } until)
        {
            return ApiResponse<ReauthenticatedToken>.AuthenticationBlocked(until, reauthentication: true);
        }

        if (failure.AuthenticationError is AuthenticationErrorKind.InvalidCredentials or AuthenticationErrorKind.InvalidSecondFactor)
        {
            return ApiResponse<ReauthenticatedToken>.ReauthenticationInvalid(failure.AuthenticationError.Value);
        }

        return ApiResponse<ReauthenticatedToken>.AuthenticationFailure(failure.AuthenticationError.Value);
    }

    /// <summary>
    /// Suma un intento fallido (contraseña o segundo factor) y aplica el bloqueo progresivo al llegar al límite.
    /// </summary>
    private async Task<ApiResponse<Session>> RegisterFailureAsync(AppUser user, DateTime now, AuthenticationErrorKind error, CancellationToken cancellationToken)
    {
        var (blocked, newLock) = await userRepository.RunWithLockAsync(user, async () =>
        {
            if (user.BlockedUntil > now)
            {
                return (true, false);
            }

            RestartIfEscalatedMatches(user, now);
            user.FailedAttempts++;
            user.LastFailedAttemptAt = now;
            var exceedsLimit = user.FailedAttempts >= accountSecurity.AttemptsBeforeLock;
            if (exceedsLimit)
            {
                user.FailedAttempts = 0;
                user.ConsecutiveLocks++;
                user.BlockedUntil = now.Add(accountSecurity.LockDuration(user.ConsecutiveLocks));
            }

            await userRepository.SaveChangesAsync(cancellationToken);
            return (exceedsLimit, exceedsLimit);
        }, cancellationToken);
        if (blocked)
        {
            if (!newLock)
            {
                return ApiResponse<Session>.AuthenticationBlocked(user.BlockedUntil.Value);
            }

            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message003, user.PublicId);
            await notices.NotifyAsync(user, SecurityNoticeType.BlockedAccount, now, cancellationToken);
            return ApiResponse<Session>.AuthenticationBlocked(user.BlockedUntil.Value);
        }

        await notices.RegisterAsync(user, AuditActions.FailedAttempt, now,
            error == AuthenticationErrorKind.InvalidSecondFactor ? "{\"step\":\"code\"}" : "{\"step\":\"password\"}", cancellationToken);
        return ApiResponse<Session>.AuthenticationFailure(error);
    }

    /// <summary>Último paso del inicio de sesión: limpia los fallos, aplica la sesión única y abre la sesión.</summary>
    private async Task<Session> CompleteStartAsync(AppUser user, DateTime now, SessionClient client, CancellationToken cancellationToken)
    {
        RestartLockStatus(user);
        user.LastAccess = now;
        if (options.UniqueSession)
        {
            await userRepository.RevokeTokensAsync(user.Id, now, RevocationReason.OtherSession, cancellationToken: cancellationToken);
        }

        var companies = await userRepository.SearchCompaniesAsync(user.Id, null, 2, cancellationToken: cancellationToken);
        var company = companies.Total == 1 ? await userRepository.GetRecentAccessAsync(user.Id, cancellationToken) : null;
        var (sessionHad, knownBrowser) = await userRepository.BrowserHistoryAsync(user.Id, Trim(client.Browser, 300), cancellationToken);

        var session = await OpenSessionAsync(user, company, Guid.NewGuid(), client, cancellationToken);
        if (sessionHad && !knownBrowser)
        {
            await notices.NotifyAsync(user, SecurityNoticeType.SessionNewStart, now, cancellationToken);
        }
        else
        {
            await notices.RegisterAsync(user, AuditActions.StartedSession, now, cancellationToken: cancellationToken);
        }

        return session;
    }

    /// <summary>Valida el código TOTP y guarda el intervalo usado para que no pueda repetirse.</summary>
    private async Task<bool> ValidateTotpAsync(AppUser user, string code, DateTime now, CancellationToken cancellationToken)
    {
        if (user.ProtectedTotpSecret is null)
        {
            return false;
        }

        var secret = protector.Unprotect(user.ProtectedTotpSecret);
        if (!Totp.TryValidate(secret, VerificationCodes.Normalize(code), now, user.LastAcceptedTotpInterval, out var interval))
        {
            return false;
        }

        return await userRepository.ConsumeTotpIntervalAsync(user, interval, cancellationToken);
    }

    /// <summary>Consume un código de recuperación MFA del usuario si coincide con uno disponible.</summary>
    private async Task<bool> UseRecoveryCodeAsync(AppUser user, string code, DateTime now, CancellationToken cancellationToken)
    {
        var hash = RecoveryCodes.Hash(code);
        if (!await accountSecurityRepository.ConsumeRecoveryCodeAsync(user.Id, hash, now, cancellationToken))
        {
            return false;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message004, user.PublicId);
        }
        return true;
    }

    /// <summary>Reinicia la escalada después de un período limpio de intentos fallidos.</summary>
    private void RestartIfEscalatedMatches(AppUser user, DateTime now)
    {
        if (user.LastFailedAttemptAt is { } lastAttempt && now >= lastAttempt.AddHours(accountSecurity.FailureFreeHoursToReset))
        {
            RestartLockStatus(user);
        }
    }

    /// <summary>Elimina errores y bloqueos después de autenticar o recuperar la cuenta correctamente.</summary>
    private static void RestartLockStatus(AppUser user)
    {
        user.FailedAttempts = 0;
        user.ConsecutiveLocks = 0;
        user.LastFailedAttemptAt = null;
        user.BlockedUntil = null;
    }

    /// <summary>Obtiene un token de confirmación vigente y evita aceptar valores vacíos.</summary>
    private async Task<AppUser> SearchConfirmationTokenAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var user = await userRepository.GetByEmailConfirmationHashAsync(SingleUseTokens.Hash(token), cancellationToken);

        return user is { Active: true, EmailConfirmationTokenExpiresAt: { } expires } && expires > Now() ? user : null;
    }

    /// <summary>Obtiene un token de recuperación vigente y evita aceptar valores vacíos.</summary>
    private async Task<AppUser> SearchRecoveryTokenAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var user = await userRepository.GetByPasswordRecoveryHashAsync(SingleUseTokens.Hash(token), cancellationToken);

        return user is { Active: true, PasswordRecoveryTokenExpiresAt: { } expires } && expires > Now() ? user : null;
    }

    /// <summary>
    /// Busca el token. Si llega uno que ya se renovó, se asume robo y se cierran todas las sesiones del usuario. Si se
    /// cerró porque el usuario entró desde otro lado (sesión única), se avisa con <see cref="AuthenticationErrorKind.ReplacedSession"/>.
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(RefreshToken Token, AuthenticationErrorKind Error)> ValidateTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return (null, AuthenticationErrorKind.InvalidSession);
        }

        var now = Now();
        var token = await userRepository.GetTokenAsync(RefreshTokens.Hash(refreshToken), cancellationToken);
        if (token is null || token.Expires <= now)
        {
            return (null, AuthenticationErrorKind.InvalidSession);
        }

        if (token.RevocationReason == RevocationReason.OtherSession)
        {
            return (null, AuthenticationErrorKind.ReplacedSession);
        }

        if (token.RevocationReason is RevocationReason.SessionClosing or RevocationReason.PasswordChange or RevocationReason.Security)
        {
            return (null, AuthenticationErrorKind.InvalidSession);
        }

        if (token.RevokedAt is not null)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message005, token.User.PublicId);
            await userRepository.RevokeTokensAsync(token.UserId, now, RevocationReason.Security, cancellationToken: cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);
            return (null, AuthenticationErrorKind.InvalidSession);
        }

        if (!token.User.Active)
        {
            return (null, AuthenticationErrorKind.InactiveAccount);
        }

        return (token, default);
    }

    /// <summary>Emite el token de refresco (cookie) y el de acceso de la sesión <paramref name="session"/>.</summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="session">Valor de entrada 'session'.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Session> OpenSessionAsync(AppUser user, CompanyAccess company, Guid session, SessionClient client, CancellationToken cancellationToken)
    {
        var now = Now();
        var refreshToken = RefreshTokens.Generate();
        var expiresRefresh = now.AddDays(options.RefreshDays);

        userRepository.AddToken(new RefreshToken
        {
            UserId = user.Id,
            User = user,
            Session = session,
            HashToken = RefreshTokens.Hash(refreshToken),
            Expires = expiresRefresh,
            CompanyId = company?.CompanyId,
            Ip = Trim(client.Ip, 45),
            Browser = Trim(client.Browser, 300)
        });

        if (company is not null)
        {
            await userRepository.MarkUseAsync(user.Id, company.CompanyId, now, cancellationToken);
        }

        await userRepository.SaveChangesAsync(cancellationToken);

        var access = issuer.Issue(user, company, session);
        var companiesTotal = (await userRepository.SearchCompaniesAsync(user.Id, null, 1, cancellationToken: cancellationToken)).Total;

        return new Session(
            access.Token,
            access.Expires,
            refreshToken,
            expiresRefresh,
            new SessionUser(user.PublicId, user.Names, user.PaternalSurname, user.MaternalSurname, user.Email, user.EmailConfirmed, user.MustChangePassword)
            {
                RecommendPasswordChange = !user.MustChangePassword && accountSecurity.RecommendPasswordChange(user.PasswordChangedAt ?? user.CreatedAt, now),
                Language = user.LanguageCode
            },
            company is null ? null : new SessionCompany(company.PublicId, company.Ruc, company.LegalName, company.Role, company.Permissions)
            {
                IsOwner = company.IsOwner,
                CompleteSettings = company.CompleteSettings
            },
            companiesTotal);
    }

    /// <summary>
    /// Obtiene la fecha y hora actuales en formato UTC.
    /// </summary>
    /// <returns>La fecha y hora UTC proporcionadas por el reloj configurado.</returns>
    private DateTime Now()
    {
        return clock.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Limita un texto a la cantidad máxima de caracteres indicada.
    /// </summary>
    /// <param name="text">Texto que se evaluará y, si corresponde, se recortará.</param>
    /// <param name="max">Cantidad máxima de caracteres que puede conservar el resultado.</param>
    /// <returns>El texto original, recortado o <see langword="null"/> cuando no se recibió texto.</returns>
    private static string Trim(string text, int max)
    {
        if (text is null || text.Length <= max)
        {
            return text;
        }

        return text[..max];
    }

    /// <summary>
    /// Hash de una contraseña cualquiera, para igualar el tiempo de respuesta cuando el correo no existe.
    /// </summary>
    private Lazy<string> PaddingHash
    {
        get
        {
            return field ??= new Lazy<string>(() => hasher.Generate(Guid.NewGuid().ToString()));
        }
    }
}