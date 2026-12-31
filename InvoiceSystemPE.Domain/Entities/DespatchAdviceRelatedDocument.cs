using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Documento relacionado a una Guía de Remisión Electrónica (catálogo 61): factura, boleta, otra guía, etc.
/// </summary>
public class DespatchAdviceRelatedDocument : AuditableEntity, ICompanyOwned
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Guía a la que pertenece.</summary>
    public long DespatchAdviceId { get; set; }

    /// <summary>Empresa propietaria, para aplicar el aislamiento multiempresa.</summary>
    public int CompanyId { get; set; }

    /// <summary>Orden de presentación.</summary>
    public short Order { get; set; }

    /// <summary>Catálogo 61: tipo de documento relacionado.</summary>
    public string DocumentType { get; set; }

    /// <summary>Serie y número (por ejemplo F001-123).</summary>
    public string Number { get; set; }

    /// <summary>RUC de quien emitió el documento (obligatorio para comprobantes y guías).</summary>
    public string IssuerRuc { get; set; }

    /// <summary>Guía a la que pertenece.</summary>
    public DespatchAdvice DespatchAdvice { get; set; }
}