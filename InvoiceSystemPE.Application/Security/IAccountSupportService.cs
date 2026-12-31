using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Operaciones de soporte de ZIARON sobre una cuenta de usuario, para cuando la persona no puede recuperarla sola
/// (perdió su teléfono y sus códigos, o es dueña de la cuenta y no hay otro administrador). Hoy se ejecutan desde la
/// línea de comandos del servidor (<c>support reset-access</c>), después de verificar la identidad según el
/// procedimiento de <c>docs/SOPORTE-RECUPERACION.md</c>; más adelante, desde el panel interno con MFA y auditoría.
/// </summary>
public interface IAccountSupportService
{
    /// <summary>
    /// Genera una contraseña temporal nueva, desactiva la verificación en dos pasos, quita bloqueos y cierra todas las
    /// sesiones de la cuenta. Registra quién lo pidió y el número de ticket en la auditoría.
    /// </summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="ticket">Número de ticket o referencia del pedido (sin datos personales).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal (se entrega a la persona por un canal seguro y la cambia al entrar).</returns>
    Task<ApiResponse<ResetAccess>> ResetAccessAsync(string email, string ticket, CancellationToken cancellationToken = default);
}