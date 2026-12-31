namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Catálogo de códigos de SUNAT (Anexo N.° 8). Tabla maestra global: la comparten todas las empresas.
/// </summary>
public class SunatCatalog : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Número del catálogo con dos dígitos: "01", "07", "51"…
    /// </summary>
    public string Number { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<SunatCatalogItem> Items { get; set; } = [];
}