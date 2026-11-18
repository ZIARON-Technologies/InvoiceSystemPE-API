namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Un código de un catálogo SUNAT, con su vigencia.
/// </summary>
public class CatalogoItem : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short CatalogoId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>
    /// Columnas adicionales del catálogo en JSON (p. ej. el código de tributo en el catálogo 07).
    /// </summary>
    public string Extras { get; set; }

    /// <summary>
    /// Si tiene valor, el código recién es válido desde esa fecha de emisión.
    /// </summary>
    public DateOnly? VigenteDesde { get; set; }

    /// <summary>
    /// Si tiene valor, el código deja de ser válido después de esa fecha de emisión.
    /// </summary>
    public DateOnly? VigenteHasta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Orden { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Catalogo Catalogo { get; set; } = null!;
}