namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Permiso incluido en un perfil predefinido.
/// </summary>
public class RoleTemplatePermission
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Perfil predefinido.
    /// </summary>
    public short RoleTemplateId { get; set; }

    /// <summary>
    /// Permiso incluido.
    /// </summary>
    public short PermissionId { get; set; }

    /// <summary>
    /// Perfil predefinido.
    /// </summary>
    public RoleTemplate RoleTemplate { get; set; }

    /// <summary>
    /// Permiso incluido.
    /// </summary>
    public Permission Permission { get; set; }
}