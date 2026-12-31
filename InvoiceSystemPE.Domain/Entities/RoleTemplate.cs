namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Perfil predefinido que se copia a cada cuenta nueva (administrador, vendedor, supervisor…). Su nombre y descripción
/// están en los textos traducidos (<c>RoleTemplate.&lt;código&gt;.Name</c> y <c>.Description</c>).
/// </summary>
public class RoleTemplate
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Código estable del perfil ("seller").
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Indica si es el perfil de administrador (tiene todos los permisos).
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Orden en la lista de perfiles.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Permisos del perfil.
    /// </summary>
    public ICollection<RoleTemplatePermission> Permissions { get; set; } = [];
}