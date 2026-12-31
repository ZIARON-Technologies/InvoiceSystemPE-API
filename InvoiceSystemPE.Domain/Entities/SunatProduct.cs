namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Catálogo N.° 25: código de producto SUNAT (UNSPSC, 8 dígitos). Tabla maestra global.
/// </summary>
public class SunatProduct : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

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
    public bool Active { get; set; } = true;
}