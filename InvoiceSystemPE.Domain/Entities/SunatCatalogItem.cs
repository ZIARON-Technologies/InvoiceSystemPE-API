namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Un código de un catálogo SUNAT, con su vigencia.
/// </summary>
public class SunatCatalogItem : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short CatalogId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Columnas adicionales del catálogo en JSON (p. ej. el código de tributo en el catálogo 07).
    /// </summary>
    public string Extras { get; set; }

    /// <summary>
    /// Si tiene valor, el código recién es válido desde esa fecha de emisión.
    /// </summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>
    /// Si tiene valor, el código deja de ser válido después de esa fecha de emisión.
    /// </summary>
    public DateOnly? ValidUntil { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SunatCatalog Catalog { get; set; }
}