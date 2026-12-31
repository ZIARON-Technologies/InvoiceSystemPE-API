using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Línea de un comprobante. Los datos del producto se copian aquí.
/// </summary>
public class DocumentLine : ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long DocumentId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ProductId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string UnitOfMeasure { get; set; } = "NIU";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatProductCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Valor unitario sin IGV.
    /// </summary>
    public decimal UnitValue { get; set; }

    /// <summary>
    /// Precio unitario con IGV.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string IgvAffectationType { get; set; } = "10";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal IgvPercentage { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Discount { get; set; }

    /// <summary>
    /// Valor de venta del ítem (base imponible).
    /// </summary>
    public decimal SaleValue { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Igv { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Icbper { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Document Document { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Product Product { get; set; }
}