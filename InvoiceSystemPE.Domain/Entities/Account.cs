namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Cliente de la plataforma: quien se registra, se suscribe y agrupa empresas.
/// </summary>
public class Account : AuditableEntity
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
    public string Name { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ContactEmail { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Subscription> Subscriptions { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Company> Companies { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<AccountUser> Users { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<ApiKey> ApiKeys { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Role> Roles { get; set; } = [];
}