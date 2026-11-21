using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Anticipo descontado en una factura final: copia los datos de la factura de anticipo tal como se informan a SUNAT.
/// </summary>
public class ComprobanteAnticipo : EntidadAuditable, IPerteneceAEmpresa
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Factura final que descuenta el anticipo.
    /// </summary>
    public long ComprobanteId { get; set; }

    /// <summary>
    /// Empresa propietaria.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Factura de anticipo descontada.
    /// </summary>
    public long AnticipoId { get; set; }

    /// <summary>
    /// Orden (identificador del pago en el XML).
    /// </summary>
    public int Orden { get; set; }

    /// <summary>
    /// Catálogo 12: 02 factura emitida por anticipos.
    /// </summary>
    public string TipoDocumento { get; set; } = null!;

    /// <summary>
    /// Serie y número del anticipo (F001-12).
    /// </summary>
    public string SerieNumero { get; set; } = null!;

    /// <summary>
    /// Fecha en que se emitió (pagó) el anticipo.
    /// </summary>
    public DateOnly FechaPago { get; set; }

    /// <summary>
    /// Importe total del anticipo (con impuestos).
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Valor de venta gravado del anticipo.
    /// </summary>
    public decimal Gravado { get; set; }

    /// <summary>
    /// Valor de venta exonerado del anticipo.
    /// </summary>
    public decimal Exonerado { get; set; }

    /// <summary>
    /// Valor de venta inafecto del anticipo.
    /// </summary>
    public decimal Inafecto { get; set; }

    /// <summary>
    /// Factura final.
    /// </summary>
    public Comprobante Comprobante { get; set; } = null!;

    /// <summary>
    /// Factura de anticipo.
    /// </summary>
    public Comprobante Anticipo { get; set; } = null!;
}