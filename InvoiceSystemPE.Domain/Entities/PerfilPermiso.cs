namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Permiso incluido en un perfil (código de <c>Common.Seguridad.Permisos</c>).</summary>
public class PerfilPermiso
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int PerfilId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Permiso { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Perfil Perfil { get; set; } = null!;
}