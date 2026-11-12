namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Permiso incluido en un perfil (código de <c>Common.Seguridad.Permisos</c>).</summary>
public class PerfilPermiso
{
    public int Id { get; set; }
    public int PerfilId { get; set; }
    public string Permiso { get; set; } = null!;

    public Perfil Perfil { get; set; } = null!;
}