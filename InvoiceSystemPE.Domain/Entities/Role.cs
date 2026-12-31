namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Perfil de acceso de una cuenta (Administrador, Emisor, Solo lectura o los que cree el cliente): qué puede
/// hacer un usuario en una empresa. Los permisos son los códigos de <c>Common.Seguridad.Permisos</c>.
/// </summary>
public class Role : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccountId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Tiene todos los permisos (también los que se agreguen después); sus permisos no se editan.
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Creado con la cuenta (Administrador, Emisor, Solo lectura).
    /// </summary>
    public bool IsPredefined { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Account Account { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<RolePermission> Permissions { get; set; } = [];
}