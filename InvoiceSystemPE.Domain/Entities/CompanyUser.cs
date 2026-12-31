using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Acceso de un usuario a una empresa, con su perfil.
/// </summary>
public class CompanyUser : AuditableEntity, ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Perfil de la cuenta dueña de la empresa: define lo que el usuario puede hacer en ella.
    /// </summary>
    public int RoleId { get; set; }

    /// <summary>
    /// Acceso habilitado. En <see langword="false"/> está suspendido (sigue en la lista de usuarios de la empresa) o
    /// dado de baja (<see cref="VoidedAt"/>).
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Fecha (UTC) en que se quitó el acceso (baja lógica). La fila se conserva para el historial: la persona deja de
    /// ver la empresa en su selector, panel y reportes, y desaparece de la lista de usuarios. Volver a darle acceso
    /// reactiva esta misma fila.
    /// </summary>
    public DateTime? VoidedAt { get; set; }

    /// <summary>
    /// Última vez que el usuario eligió esta empresa (para mostrar primero las recientes).
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AppUser User { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Role Role { get; set; }
}