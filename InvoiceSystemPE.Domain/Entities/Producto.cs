using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Producto o servicio que vende una empresa.
/// </summary>
public class Producto : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>
    /// Catálogo 03: NIU unidad, ZZ servicio…
    /// </summary>
    public string UnidadMedida { get; set; } = "NIU";

    /// <summary>
    /// Precio unitario con IGV.
    /// </summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Moneda { get; set; } = "PEN";

    /// <summary>
    /// Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto…
    /// </summary>
    public string TipoAfectacionIgv { get; set; } = "10";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool AfectoIcbper { get; set; }

    /// <summary>
    /// Catálogo 25 (opcional).
    /// </summary>
    public string CodigoProductoSunat { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;
}