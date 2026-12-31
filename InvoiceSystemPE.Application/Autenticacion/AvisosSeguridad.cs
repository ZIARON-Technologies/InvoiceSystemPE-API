using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Registra los eventos de seguridad de una cuenta en la auditoría y, si corresponde, avisa por correo a su dueño.
/// Un correo que no sale nunca interrumpe la operación que lo originó.
/// </summary>
public interface IAvisosSeguridad
{
    /// <summary>Registra el evento en la auditoría (sin avisar por correo).</summary>
    /// <param name="usuario">Dueño de la cuenta.</param>
    /// <param name="accion">Código de <see cref="AccionesAuditoria"/>.</param>
    /// <param name="ahora">Momento del evento (UTC).</param>
    /// <param name="detalle">Detalle JSON sin secretos ni datos personales (opcional).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar el registro.</returns>
    Task RegistrarAsync(Usuario usuario, string accion, DateTime ahora, string detalle = null, CancellationToken cancellationToken = default);

    /// <summary>Registra el evento y avisa por correo al dueño de la cuenta.</summary>
    /// <param name="usuario">Dueño de la cuenta.</param>
    /// <param name="tipo">Qué cambió.</param>
    /// <param name="ahora">Momento del evento (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al registrar y entregar el aviso.</returns>
    Task NotificarAsync(Usuario usuario, TipoAvisoSeguridad tipo, DateTime ahora, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class AvisosSeguridad(IRegistroAuditoria auditoria, IServicioCorreo correo, IClienteActual cliente, ILogger<AvisosSeguridad> logger) : IAvisosSeguridad
{
    /// <inheritdoc />
    public Task RegistrarAsync(Usuario usuario, string accion, DateTime ahora, string detalle = null, CancellationToken cancellationToken = default)
    {
        return auditoria.RegistrarAsync(new Auditoria
        {
            UsuarioId = usuario.Id,
            Accion = accion,
            Entidad = nameof(Usuario),
            EntidadId = usuario.IdPublico.ToString(),
            Detalle = detalle,
            Fecha = ahora
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task NotificarAsync(Usuario usuario, TipoAvisoSeguridad tipo, DateTime ahora, CancellationToken cancellationToken = default)
    {
        await RegistrarAsync(usuario, Accion(tipo), ahora, cancellationToken: cancellationToken);
        if (!correo.Disponible)
        {
            return;
        }

        try
        {
            await correo.EnviarAsync(new CorreoAvisoSeguridad(usuario.Correo, usuario.Nombres, tipo, ahora, cliente.Ip, cliente.Navegador), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message006, tipo, usuario.IdPublico);
        }
    }

    /// <summary>Código de auditoría de cada aviso.</summary>
    /// <param name="tipo">Tipo de aviso.</param>
    /// <returns>El código de <see cref="AccionesAuditoria"/>.</returns>
    public static string Accion(TipoAvisoSeguridad tipo)
    {
        return tipo switch
        {
            TipoAvisoSeguridad.VerificacionDosPasosActivada => AccionesAuditoria.VerificacionActivada,
            TipoAvisoSeguridad.VerificacionDosPasosDesactivada => AccionesAuditoria.VerificacionDesactivada,
            TipoAvisoSeguridad.CodigosRecuperacionNuevos => AccionesAuditoria.CodigosNuevos,
            TipoAvisoSeguridad.ClaveCambiada => AccionesAuditoria.ClaveCambiada,
            TipoAvisoSeguridad.CuentaBloqueada => AccionesAuditoria.CuentaBloqueada,
            TipoAvisoSeguridad.NuevoInicioSesion => AccionesAuditoria.SesionNuevoEquipo,
            TipoAvisoSeguridad.TelefonoVerificado => AccionesAuditoria.TelefonoVerificado,
            TipoAvisoSeguridad.AccesoRestablecido => AccionesAuditoria.AccesoRestablecido,
            TipoAvisoSeguridad.CorreoConfirmado => AccionesAuditoria.CorreoConfirmado,
            _ => AccionesAuditoria.PrefijoCuenta + "cambio"
        };
    }
}