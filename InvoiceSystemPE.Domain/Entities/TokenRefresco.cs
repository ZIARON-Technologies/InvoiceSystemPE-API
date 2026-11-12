namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Sesión abierta de un usuario en un navegador. El token viaja en una cookie HttpOnly y aquí solo se guarda
/// su hash. Cada renovación revoca el token usado y emite uno nuevo (rotación); si llega uno ya revocado, se
/// asume robo y se cierran todas las sesiones del usuario.
/// </summary>
public class TokenRefresco : EntidadAuditable
{
    public long Id { get; set; }
    public int UsuarioId { get; set; }
    /// <summary>SHA-256 del token en hexadecimal; nunca el token.</summary>
    public string HashToken { get; set; } = null!;
    public DateTime Expira { get; set; }
    public DateTime? RevocadoEl { get; set; }
    /// <summary>Empresa con la que se trabajaba en esta sesión (se conserva al renovar).</summary>
    public int? EmpresaId { get; set; }
    public string? Ip { get; set; }
    public string? Navegador { get; set; }

    public Usuario Usuario { get; set; } = null!;
    public Empresa? Empresa { get; set; }

    public bool EstaVigente(DateTime ahora) => RevocadoEl is null && Expira > ahora;
}