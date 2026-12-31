using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Avisos por correo al dar acceso a una empresa: a quien no tiene cuenta le llega una invitación con un enlace de un
/// solo uso para crear su contraseña (nadie más la conoce); a quien ya tiene cuenta, un aviso del acceso nuevo.
/// Sin proveedor de correo no hace nada (<see cref="Available"/> es <see langword="false"/>).
/// </summary>
public interface IUserInvitations
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    bool Available { get; }

    /// <summary>Deja en el usuario el enlace de invitación (solo su hash) y devuelve el token para el correo.</summary>
    /// <param name="user">Usuario nuevo, aún sin guardar.</param>
    /// <returns>El token del enlace.</returns>
    string Prepare(AppUser user);

    /// <summary>Envía la invitación. Un fallo queda en el log: la persona puede pedir otro enlace.</summary>
    /// <param name="user">Usuario invitado.</param>
    /// <param name="token">Token de <see cref="Prepare"/>.</param>
    /// <param name="company">Razón social de la empresa.</param>
    /// <param name="inviter">Nombre de quien invita.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SendAsync(AppUser user, string token, string company, string inviter, CancellationToken cancellationToken = default);

    /// <summary>Avisa a una persona con cuenta que recibió acceso a otra empresa.</summary>
    /// <param name="user">Usuario con cuenta.</param>
    /// <param name="company">Razón social de la empresa.</param>
    /// <param name="inviter">Nombre de quien le dio acceso.</param>
    /// <param name="role">Perfil asignado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task NotifyAccessAsync(AppUser user, string company, string inviter, string role, CancellationToken cancellationToken = default);
}