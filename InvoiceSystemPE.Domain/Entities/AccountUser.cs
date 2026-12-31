namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Usuarios que administran una cuenta (plan, empresas, API keys).
/// </summary>
public class AccountUser : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccountId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool IsOwner { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Account Account { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AppUser User { get; set; }
}