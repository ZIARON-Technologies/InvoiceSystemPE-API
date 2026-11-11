namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Catálogo de códigos de SUNAT (Anexo N.° 8). Tabla maestra global: la comparten todas las empresas.</summary>
public class CatalogoEntity : AuditableEntity
{
    public short Id { get; set; }
    /// <summary>Número del catálogo con dos dígitos: "01", "07", "51"…</summary>
    public string Numero { get; set; } = null!;
    public string Nombre { get; set; } = null!;
    public bool Activo { get; set; } = true;

    public ICollection<CatalogoItemEntity> Items { get; set; } = [];
}
