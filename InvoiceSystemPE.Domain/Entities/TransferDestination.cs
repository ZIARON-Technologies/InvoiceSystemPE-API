namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Destino bancario de la plataforma, conservado para trazabilidad después de su baja.</summary>
public sealed class TransferDestination : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Entidad financiera del catálogo que recibe los pagos.</summary>
    public int FinancialInstitutionId { get; set; }

    /// <summary>Entidad financiera vinculada al destino.</summary>
    public FinancialInstitution FinancialInstitution { get; set; }

    /// <summary>Nombre de la entidad financiera.</summary>
    public string Entity { get; set; }

    /// <summary>Titular de la cuenta de destino.</summary>
    public string Holder { get; set; }

    /// <summary>Moneda de la cuenta.</summary>
    public string Currency { get; set; }

    /// <summary>Número de cuenta de destino.</summary>
    public string AccountNumber { get; set; }

    /// <summary>Cuenta interbancaria, si corresponde.</summary>
    public string Cci { get; set; }

    /// <summary>Indica si se muestra como destino para transferencias nuevas.</summary>
    public bool Active { get; set; } = true;
}