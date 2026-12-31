using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Avisos por correo al dar acceso a una empresa: a quien no tiene cuenta le llega una invitación con un enlace de un
/// solo uso para crear su contraseña (nadie más la conoce); a quien ya tiene cuenta, un aviso del acceso nuevo.
/// Sin proveedor de correo no hace nada (<see cref="Available"/> es <see langword="false"/>).
/// </summary>
public sealed class UserInvitations(IEmailService email, EmailOptions options, TimeProvider clock, ILogger<UserInvitations> logger) : IUserInvitations
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    public bool Available => email.Available;

    /// <summary>Deja en el usuario el enlace de invitación (solo su hash) y devuelve el token para el correo.</summary>
    /// <param name="user">Usuario nuevo, aún sin guardar.</param>
    /// <returns>El token del enlace.</returns>
    public string Prepare(AppUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        var token = SingleUseTokens.Generate();
        user.PasswordRecoveryTokenHash = SingleUseTokens.Hash(token);
        user.PasswordRecoveryTokenExpiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(options.TokenValidityMinutes);
        return token;
    }

    /// <summary>Envía la invitación. Un fallo queda en el log: la persona puede pedir otro enlace.</summary>
    /// <param name="user">Usuario invitado.</param>
    /// <param name="token">Token de <see cref="Prepare"/>.</param>
    /// <param name="company">Razón social de la empresa.</param>
    /// <param name="inviter">Nombre de quien invita.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SendAsync(AppUser user, string token, string company, string inviter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        try
        {
            await email.SendAsync(new InvitationEmail(user.Email, user.Names, company, inviter, token, options.TokenValidityMinutes) { Language = user.LanguageCode }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message057, user.PublicId);
        }
    }

    /// <summary>Avisa a una persona con cuenta que recibió acceso a otra empresa.</summary>
    /// <param name="user">Usuario con cuenta.</param>
    /// <param name="company">Razón social de la empresa.</param>
    /// <param name="inviter">Nombre de quien le dio acceso.</param>
    /// <param name="role">Perfil asignado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task NotifyAccessAsync(AppUser user, string company, string inviter, string role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!email.Available)
        {
            return;
        }

        try
        {
            var title = string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailContent.Message028, company);
            var message = string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailContent.Message029, inviter, company, role);
            await email.SendAsync(new AlertEmail(user.Email, user.Names, title, message, "/start") { Language = user.LanguageCode }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message057, user.PublicId);
        }
    }
}