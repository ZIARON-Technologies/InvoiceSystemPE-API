using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Serie de numeración por tipo de documento (F001, B001…).
/// </summary>
public class DocumentSeries : AuditableEntity, ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Catálogo 01: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.
    /// </summary>
    public string DocumentType { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Último número usado; el siguiente comprobante toma LastNumber + 1.
    /// </summary>
    public int LastNumber { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }
}