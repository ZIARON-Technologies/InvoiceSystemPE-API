using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Sesión abierta de un usuario en un navegador. El token viaja en una cookie HttpOnly y aquí solo se guarda
/// su hash. Cada renovación revoca el token usado y emite uno nuevo (rotación); si llega uno ya revocado, se
/// asume robo y se cierran todas las sesiones del usuario.
/// </summary>
public class TokenRefresco : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int UsuarioId { get; set; }

    /// <summary>
    /// Identificador de la sesión: se conserva al renovar y al cambiar de empresa (cada vez cambia el token, no la
    /// sesión). Viaja en el token de acceso (claim <c>sid</c>) para cerrar la sesión de inmediato si se revoca.
    /// </summary>
    public Guid Sesion { get; set; }

    /// <summary>
    /// SHA-256 del token en hexadecimal; nunca el token.
    /// </summary>
    public string HashToken { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Expira { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? RevocadoEl { get; set; }

    /// <summary>
    /// Por qué se revocó (null si sigue vigente).
    /// </summary>
    public MotivoRevocacion? MotivoRevocacion { get; set; }

    /// <summary>
    /// Empresa con la que se trabajaba en esta sesión (se conserva al renovar).
    /// </summary>
    public int? EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ip { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Navegador { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Usuario Usuario { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool EstaVigente(DateTime ahora)
    {
        return RevocadoEl is null && Expira > ahora;
    }

    /// <summary>
    /// Cierra la sesión de este token.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="motivo">Valor de entrada 'motivo'.</param>
    public void Revocar(DateTime ahora, MotivoRevocacion motivo)
    {
        RevocadoEl = ahora;
        MotivoRevocacion = motivo;
    }
}