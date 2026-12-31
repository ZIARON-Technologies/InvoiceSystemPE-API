namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Permiso que se puede dar a un perfil de empresa. El código es el que exige la autorización de la API
/// (<c>Common/Security/Permissions</c>); su nombre y descripción están en los textos traducidos
/// (<c>Permission.&lt;código&gt;.Name</c> y <c>.Description</c>).
/// </summary>
public class Permission
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Código estable del permiso ("documents.issue").
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Grupo al que pertenece.
    /// </summary>
    public short PermissionGroupId { get; set; }

    /// <summary>
    /// Orden dentro del grupo.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Grupo al que pertenece.
    /// </summary>
    public PermissionGroup PermissionGroup { get; set; }
}