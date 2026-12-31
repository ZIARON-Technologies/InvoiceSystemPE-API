namespace InvoiceSystemPE.Application.Catalogs;

/// <summary>Catálogo SUNAT con sus elementos vigentes.</summary>
public sealed record CatalogDetail(string Number, string Name, IEnumerable<CatalogItem> Items);