namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Persona que entra al panel. Puede trabajar en varias empresas con un rol distinto en cada una.</summary>
public class Usuario : EntidadAuditable
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public string Correo { get; set; } = null!;
    public string Nombres { get; set; } = null!;
    public string Apellidos { get; set; } = null!;
    public string? Telefono { get; set; }
    /// <summary>Hash con sal; nunca la contraseña.</summary>
    public string PasswordHash { get; set; } = null!;
    public bool CorreoConfirmado { get; set; }
    /// <summary>La contraseña es temporal (la puso un administrador): debe cambiarla al entrar.</summary>
    public bool DebeCambiarClave { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<CuentaUsuario> Cuentas { get; set; } = [];
    public ICollection<EmpresaUsuario> Empresas { get; set; } = [];
}