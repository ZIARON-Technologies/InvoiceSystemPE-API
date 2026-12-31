namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Entidad que recibe transferencias, administrada por personal autorizado de plataforma.</summary>
public sealed class FinancialInstitution : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Identificador público inmutable.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Código estable de la entidad.</summary>
    public string Code { get; set; }

    /// <summary>Nombre que se muestra al operador.</summary>
    public string Name { get; set; }

    /// <summary>Indica si la entidad se puede utilizar para nuevas revisiones.</summary>
    public bool Active { get; set; } = true;
}