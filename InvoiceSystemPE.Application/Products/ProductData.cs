namespace InvoiceSystemPE.Application.Products;

/// <summary>
/// Datos editables de un producto o servicio de la empresa.
/// </summary>
public sealed record ProductData(string Code, string Description, string UnitOfMeasure, decimal UnitPrice,
    string Currency, string IgvAffectationType, bool IcbperTaxable, string SunatProductCode);