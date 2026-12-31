namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Permiso incluido en un perfil (código de <c>Common.Seguridad.Permisos</c>).</summary>
public class RolePermission
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int RoleId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Permission { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Role Role { get; set; }
}