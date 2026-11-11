namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Usuarios que administran una cuenta (plan, empresas, API keys).</summary>
public class CuentaUsuario : EntidadAuditable
{
    public int Id { get; set; }
    public int CuentaId { get; set; }
    public int UsuarioId { get; set; }
    public bool EsPropietario { get; set; }

    public Cuenta Cuenta { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}