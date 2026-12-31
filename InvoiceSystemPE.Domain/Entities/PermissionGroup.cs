namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Grupo de permisos de una empresa (ventas, guías, catálogos…), para ordenarlos en la pantalla de perfiles. Su nombre
/// está en los textos traducidos (<c>PermissionGroup.&lt;código&gt;</c>).
/// </summary>
public class PermissionGroup
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Código estable del grupo ("sales").
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Orden en la pantalla.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Permisos del grupo.
    /// </summary>
    public ICollection<Permission> Permissions { get; set; } = [];
}