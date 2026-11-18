using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Acceso de un usuario a una empresa, con su perfil.
/// </summary>
public class EmpresaUsuario : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int UsuarioId { get; set; }

    /// <summary>
    /// Perfil de la cuenta dueña de la empresa: define lo que el usuario puede hacer en ella.
    /// </summary>
    public int PerfilId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Última vez que el usuario eligió esta empresa (para mostrar primero las recientes).
    /// </summary>
    public DateTime? UltimoUso { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Usuario Usuario { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Perfil Perfil { get; set; } = null!;
}