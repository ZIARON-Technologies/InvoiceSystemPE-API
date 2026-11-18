using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Línea de un comprobante. Los datos del producto se copian aquí.
/// </summary>
public class ComprobanteItem : IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long ComprobanteId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Orden { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ProductoId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string UnidadMedida { get; set; } = "NIU";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CodigoProductoSunat { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Cantidad { get; set; }

    /// <summary>
    /// Valor unitario sin IGV.
    /// </summary>
    public decimal ValorUnitario { get; set; }

    /// <summary>
    /// Precio unitario con IGV.
    /// </summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string TipoAfectacionIgv { get; set; } = "10";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal PorcentajeIgv { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Descuento { get; set; }

    /// <summary>
    /// Valor de venta del ítem (base imponible).
    /// </summary>
    public decimal ValorVenta { get; set; }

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
    public Comprobante Comprobante { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Producto Producto { get; set; }
}