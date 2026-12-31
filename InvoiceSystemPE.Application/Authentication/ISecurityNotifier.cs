using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Registra los eventos de seguridad de una cuenta en la auditoría y, si corresponde, avisa por correo a su dueño.
/// Un correo que no sale nunca interrumpe la operación que lo originó.
/// </summary>
public interface ISecurityNotifier
{
    /// <summary>Registra el evento en la auditoría (sin avisar por correo).</summary>
    /// <param name="user">Dueño de la cuenta.</param>
    /// <param name="action">Código de <see cref="AuditActions"/>.</param>
    /// <param name="now">Momento del evento (UTC).</param>
    /// <param name="detail">Detalle JSON sin secretos ni datos personales (opcional).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar el registro.</returns>
    Task RegisterAsync(AppUser user, string action, DateTime now, string detail = null, CancellationToken cancellationToken = default);

    /// <summary>Registra el evento y avisa por correo al dueño de la cuenta.</summary>
    /// <param name="user">Dueño de la cuenta.</param>
    /// <param name="type">Qué cambió.</param>
    /// <param name="now">Momento del evento (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al registrar y entregar el aviso.</returns>
    Task NotifyAsync(AppUser user, SecurityNoticeType type, DateTime now, CancellationToken cancellationToken = default);
}