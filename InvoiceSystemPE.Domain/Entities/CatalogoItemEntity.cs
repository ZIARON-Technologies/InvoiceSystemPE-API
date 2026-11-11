namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Un código de un catálogo SUNAT, con su vigencia.</summary>
public class CatalogoItemEntity : AuditableEntity
{
    public int Id { get; set; }
    public short CatalogoId { get; set; }
    public string Codigo { get; set; } = null!;
    public string Descripcion { get; set; } = null!;
    /// <summary>Columnas adicionales del catálogo en JSON (p. ej. el código de tributo en el catálogo 07).</summary>
    public string? Extras { get; set; }
    /// <summary>Si tiene valor, el código recién es válido desde esa fecha de emisión.</summary>
    public DateOnly? VigenteDesde { get; set; }
    /// <summary>Si tiene valor, el código deja de ser válido después de esa fecha de emisión.</summary>
    public DateOnly? VigenteHasta { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;

    public CatalogoEntity Catalogo { get; set; } = null!;
}
