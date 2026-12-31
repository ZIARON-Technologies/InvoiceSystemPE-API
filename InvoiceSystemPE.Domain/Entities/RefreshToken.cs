using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Sesión abierta de un usuario en un navegador. El token viaja en una cookie HttpOnly y aquí solo se guarda
/// su hash. Cada renovación revoca el token usado y emite uno nuevo (rotación); si llega uno ya revocado, se
/// asume robo y se cierran todas las sesiones del usuario.
/// </summary>
public class RefreshToken : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Identificador de la sesión: se conserva al renovar y al cambiar de empresa (cada vez cambia el token, no la
    /// sesión). Viaja en el token de acceso (claim <c>sid</c>) para cerrar la sesión de inmediato si se revoca.
    /// </summary>
    public Guid Session { get; set; }

    /// <summary>
    /// SHA-256 del token en hexadecimal; nunca el token.
    /// </summary>
    public string HashToken { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Expires { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Por qué se revocó (null si sigue vigente).
    /// </summary>
    public RevocationReason? RevocationReason { get; set; }

    /// <summary>
    /// Empresa con la que se trabajaba en esta sesión (se conserva al renovar).
    /// </summary>
    public int? CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ip { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Browser { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AppUser User { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool IsCurrent(DateTime now)
    {
        return RevokedAt is null && Expires > now;
    }

    /// <summary>
    /// Cierra la sesión de este token.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="reason">Valor de entrada 'reason'.</param>
    public void Revoke(DateTime now, RevocationReason reason)
    {
        RevokedAt = now;
        RevocationReason = reason;
    }
}