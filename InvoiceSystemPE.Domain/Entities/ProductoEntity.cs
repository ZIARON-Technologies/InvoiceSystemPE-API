using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Producto o servicio que vende una empresa.</summary>
public class ProductoEntity : AuditableEntity, IPerteneceAEmpresa
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int EmpresaId { get; set; }
    public string Codigo { get; set; } = null!;
    public string Descripcion { get; set; } = null!;
    /// <summary>Catálogo 03: NIU unidad, ZZ servicio…</summary>
    public string UnidadMedida { get; set; } = "NIU";
    /// <summary>Precio unitario con IGV.</summary>
    public decimal PrecioUnitario { get; set; }
    public string Moneda { get; set; } = "PEN";
    /// <summary>Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto…</summary>
    public string TipoAfectacionIgv { get; set; } = "10";
    public bool AfectoIcbper { get; set; }
    /// <summary>Catálogo 25 (opcional).</summary>
    public string? CodigoProductoSunat { get; set; }
    public bool Activo { get; set; } = true;

    public EmpresaEntity Empresa { get; set; } = null!;
}
