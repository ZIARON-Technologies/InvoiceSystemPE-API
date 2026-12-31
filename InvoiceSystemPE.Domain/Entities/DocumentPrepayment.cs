using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Anticipo descontado en una factura final: copia los datos de la factura de anticipo tal como se informan a SUNAT.
/// </summary>
public class DocumentPrepayment : AuditableEntity, ICompanyOwned
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Factura final que descuenta el anticipo.
    /// </summary>
    public long DocumentId { get; set; }

    /// <summary>
    /// Empresa propietaria.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Factura de anticipo descontada.
    /// </summary>
    public long PrepaymentId { get; set; }

    /// <summary>
    /// Orden (identificador del pago en el XML).
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Catálogo 12: 02 factura emitida por anticipos.
    /// </summary>
    public string DocumentType { get; set; }

    /// <summary>
    /// Serie y número del anticipo (F001-12).
    /// </summary>
    public string SeriesNumber { get; set; }

    /// <summary>
    /// Fecha en que se emitió (pagó) el anticipo.
    /// </summary>
    public DateOnly PaymentDate { get; set; }

    /// <summary>
    /// Importe total del anticipo (con impuestos).
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Valor de venta gravado del anticipo.
    /// </summary>
    public decimal Taxable { get; set; }

    /// <summary>
    /// Valor de venta exonerado del anticipo.
    /// </summary>
    public decimal Exempt { get; set; }

    /// <summary>
    /// Valor de venta inafecto del anticipo.
    /// </summary>
    public decimal Nontaxable { get; set; }

    /// <summary>
    /// Factura final.
    /// </summary>
    public Document Document { get; set; }

    /// <summary>
    /// Factura de anticipo.
    /// </summary>
    public Document Prepayment { get; set; }
}