namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Persona que entra al panel. Puede trabajar en varias empresas con un rol distinto en cada una.</summary>
public class UsuarioEntity : AuditableEntity
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public string Correo { get; set; } = null!;
    public string Nombres { get; set; } = null!;
    public string Apellidos { get; set; } = null!;
    /// <summary>Hash con sal; nunca la contraseña.</summary>
    public string PasswordHash { get; set; } = null!;
    public bool CorreoConfirmado { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<CuentaUsuarioEntity> Cuentas { get; set; } = [];
    public ICollection<EmpresaUsuarioEntity> Empresas { get; set; } = [];
}
