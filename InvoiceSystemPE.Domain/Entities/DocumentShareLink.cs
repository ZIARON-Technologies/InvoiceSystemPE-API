using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Acceso temporal, revocable y público a la representación impresa de un comprobante. Solo se persiste el hash del
/// token; el valor que viaja en el enlace se muestra una única vez al crearlo.
/// </summary>
public sealed class DocumentShareLink : AuditableEntity, ICompanyOwned
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Empresa propietaria del comprobante compartido.</summary>
    public int CompanyId { get; set; }

    /// <summary>Comprobante que se puede consultar mediante este enlace.</summary>
    public long DocumentId { get; set; }

    /// <summary>Hash SHA-256 hexadecimal del token público; el token en claro nunca se guarda.</summary>
    public string HashToken { get; set; }

    /// <summary>Vencimiento en UTC.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Cuándo se revocó, si aplica.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Usuario que revocó el enlace, si aplica.</summary>
    public int? RevokedBy { get; set; }

    /// <summary>Última vez que el enlace se usó, en UTC.</summary>
    public DateTime? LastAccessAt { get; set; }

    /// <summary>Cantidad de consultas válidas del enlace.</summary>
    public int Accesses { get; set; }

    /// <summary>Comprobante asociado.</summary>
    public Document Document { get; set; }
}