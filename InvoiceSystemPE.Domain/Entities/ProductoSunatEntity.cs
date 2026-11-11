namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Catálogo N.° 25: código de producto SUNAT (UNSPSC, 8 dígitos). Tabla maestra global.</summary>
public class ProductoSunatEntity : AuditableEntity
{
    public int Id { get; set; }
    public string Codigo { get; set; } = null!;
    public string Descripcion { get; set; } = null!;
    public bool Activo { get; set; } = true;
}
