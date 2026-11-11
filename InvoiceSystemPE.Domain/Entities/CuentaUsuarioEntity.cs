namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Usuarios que administran una cuenta (plan, empresas, API keys).</summary>
public class CuentaUsuarioEntity : AuditableEntity
{
    public int Id { get; set; }
    public int CuentaId { get; set; }
    public int UsuarioId { get; set; }
    public bool EsPropietario { get; set; }

    public CuentaEntity Cuenta { get; set; } = null!;
    public UsuarioEntity Usuario { get; set; } = null!;
}
