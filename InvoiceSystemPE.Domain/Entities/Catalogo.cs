namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Catálogo de códigos de SUNAT (Anexo N.° 8). Tabla maestra global: la comparten todas las empresas.
/// </summary>
public class Catalogo : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Número del catálogo con dos dígitos: "01", "07", "51"…
    /// </summary>
    public string Numero { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<CatalogoItem> Items { get; set; } = [];
}