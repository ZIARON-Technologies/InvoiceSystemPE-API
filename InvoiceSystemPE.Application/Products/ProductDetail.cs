namespace InvoiceSystemPE.Application.Products;

/// <summary>
/// Producto listo para mostrar o elegir al emitir.
/// </summary>
public sealed record ProductDetail(Guid PublicId, string Code, string Description, string UnitOfMeasure,
    decimal UnitPrice, string Currency, string IgvAffectationType, bool IcbperTaxable, string SunatProductCode, bool Active)
{
    /// <summary>En cuántos comprobantes vigentes se vendió.</summary>
    public int Sales { get; init; }

    /// <summary>Fecha de la última venta (hora de Perú).</summary>
    public DateTime? LastSale { get; init; }
}