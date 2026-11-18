namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Perfil de acceso de una cuenta (Administrador, Emisor, Solo lectura o los que cree el cliente): qué puede
/// hacer un usuario en una empresa. Los permisos son los códigos de <c>Common.Seguridad.Permisos</c>.
/// </summary>
public class Perfil : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CuentaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Descripcion { get; set; }

    /// <summary>
    /// Tiene todos los permisos (también los que se agreguen después); sus permisos no se editan.
    /// </summary>
    public bool EsAdministrador { get; set; }

    /// <summary>
    /// Creado con la cuenta (Administrador, Emisor, Solo lectura).
    /// </summary>
    public bool EsPredefinido { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Cuenta Cuenta { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<PerfilPermiso> Permisos { get; set; } = [];
}