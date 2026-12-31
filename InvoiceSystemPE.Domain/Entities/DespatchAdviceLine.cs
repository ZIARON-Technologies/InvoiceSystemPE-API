using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Bien o mercadería trasladada en una Guía de Remisión Electrónica.
/// </summary>
public class DespatchAdviceLine : AuditableEntity, ICompanyOwned
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Guía a la que pertenece el bien trasladado.</summary>
    public long DespatchAdviceId { get; set; }

    /// <summary>Empresa propietaria, para aplicar el aislamiento multiempresa.</summary>
    public int CompanyId { get; set; }

    /// <summary>Orden de presentación dentro de la guía.</summary>
    public short Order { get; set; }

    /// <summary>Código interno del producto, si existe.</summary>
    public string Code { get; set; }

    /// <summary>Descripción legal del bien trasladado.</summary>
    public string Description { get; set; }

    /// <summary>Unidad de medida del catálogo 03.</summary>
    public string UnitOfMeasure { get; set; }

    /// <summary>Cantidad trasladada.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Guía a la que pertenece el ítem.</summary>
    public DespatchAdvice DespatchAdvice { get; set; }
}