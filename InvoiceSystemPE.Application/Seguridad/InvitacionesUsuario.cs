using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>
/// Avisos por correo al dar acceso a una empresa: a quien no tiene cuenta le llega una invitación con un enlace de un
/// solo uso para crear su contraseña (nadie más la conoce); a quien ya tiene cuenta, un aviso del acceso nuevo.
/// Sin proveedor de correo no hace nada (<see cref="Disponible"/> es <see langword="false"/>).
/// </summary>
public interface IInvitacionesUsuario
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    bool Disponible { get; }

    /// <summary>Deja en el usuario el enlace de invitación (solo su hash) y devuelve el token para el correo.</summary>
    /// <param name="usuario">Usuario nuevo, aún sin guardar.</param>
    /// <returns>El token del enlace.</returns>
    string Preparar(Usuario usuario);

    /// <summary>Envía la invitación. Un fallo queda en el log: la persona puede pedir otro enlace.</summary>
    /// <param name="usuario">Usuario invitado.</param>
    /// <param name="token">Token de <see cref="Preparar"/>.</param>
    /// <param name="empresa">Razón social de la empresa.</param>
    /// <param name="invitador">Nombre de quien invita.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task EnviarAsync(Usuario usuario, string token, string empresa, string invitador, CancellationToken cancellationToken = default);

    /// <summary>Avisa a una persona con cuenta que recibió acceso a otra empresa.</summary>
    /// <param name="usuario">Usuario con cuenta.</param>
    /// <param name="empresa">Razón social de la empresa.</param>
    /// <param name="invitador">Nombre de quien le dio acceso.</param>
    /// <param name="perfil">Perfil asignado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task AvisarAccesoAsync(Usuario usuario, string empresa, string invitador, string perfil, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class InvitacionesUsuario(IServicioCorreo correo, OpcionesCorreo opciones, TimeProvider reloj, ILogger<InvitacionesUsuario> logger) : IInvitacionesUsuario
{
    /// <inheritdoc />
    public bool Disponible => correo.Disponible;

    /// <inheritdoc />
    public string Preparar(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        var token = TokensUnSoloUso.Generar();
        usuario.HashTokenRecuperacionClave = TokensUnSoloUso.Hash(token);
        usuario.TokenRecuperacionClaveExpira = reloj.GetUtcNow().UtcDateTime.AddMinutes(opciones.MinutosVigenciaToken);
        return token;
    }

    /// <inheritdoc />
    public async Task EnviarAsync(Usuario usuario, string token, string empresa, string invitador, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        try
        {
            await correo.EnviarAsync(new CorreoInvitacion(usuario.Correo, usuario.Nombres, empresa, invitador, token, opciones.MinutosVigenciaToken), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message057, usuario.IdPublico);
        }
    }

    /// <inheritdoc />
    public async Task AvisarAccesoAsync(Usuario usuario, string empresa, string invitador, string perfil, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        if (!correo.Disponible)
        {
            return;
        }

        try
        {
            var titulo = string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailContent.Message028, empresa);
            var mensaje = string.Format(CultureInfo.CurrentCulture, AppResponseMessages.EmailContent.Message029, invitador, empresa, perfil);
            await correo.EnviarAsync(new CorreoAlerta(usuario.Correo, usuario.Nombres, titulo, mensaje, "/inicio"), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message057, usuario.IdPublico);
        }
    }
}