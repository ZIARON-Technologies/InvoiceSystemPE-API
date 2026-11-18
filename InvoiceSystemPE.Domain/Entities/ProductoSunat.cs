namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Catálogo N.° 25: código de producto SUNAT (UNSPSC, 8 dígitos). Tabla maestra global.
/// </summary>
public class ProductoSunat : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;
}