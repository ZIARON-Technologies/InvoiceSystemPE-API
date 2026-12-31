using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Producto o servicio que vende una empresa.
/// </summary>
public class Product : AuditableEntity, ICompanyOwned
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
    public int CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Catálogo 03: NIU unidad, ZZ servicio…
    /// </summary>
    public string UnitOfMeasure { get; set; } = "NIU";

    /// <summary>
    /// Precio unitario con IGV.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Currency { get; set; } = "PEN";

    /// <summary>
    /// Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto…
    /// </summary>
    public string IgvAffectationType { get; set; } = "10";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool IcbperTaxable { get; set; }

    /// <summary>
    /// Catálogo 25 (opcional).
    /// </summary>
    public string SunatProductCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }
}