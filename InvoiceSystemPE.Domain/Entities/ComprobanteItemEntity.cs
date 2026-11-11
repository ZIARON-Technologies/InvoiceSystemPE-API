using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Línea de un comprobante. Los datos del producto se copian aquí.</summary>
public class ComprobanteItemEntity : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ComprobanteId { get; set; }
    public int Orden { get; set; }
    public int? ProductoId { get; set; }
    public string? Codigo { get; set; }
    public string Descripcion { get; set; } = null!;
    public string UnidadMedida { get; set; } = "NIU";
    public string? CodigoProductoSunat { get; set; }
    public decimal Cantidad { get; set; }
    /// <summary>Valor unitario sin IGV.</summary>
    public decimal ValorUnitario { get; set; }
    /// <summary>Precio unitario con IGV.</summary>
    public decimal PrecioUnitario { get; set; }
    public string TipoAfectacionIgv { get; set; } = "10";
    public decimal PorcentajeIgv { get; set; }
    public decimal Descuento { get; set; }
    /// <summary>Valor de venta del ítem (base imponible).</summary>
    public decimal ValorVenta { get; set; }
    public decimal Igv { get; set; }
    public decimal Icbper { get; set; }
    public decimal Total { get; set; }

    public ComprobanteEntity Comprobante { get; set; } = null!;
    public ProductoEntity? Producto { get; set; }
}
