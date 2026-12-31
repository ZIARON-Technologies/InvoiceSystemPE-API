namespace InvoiceSystemPE.Application.Catalogs;

/// <summary>Código y vigencia de un elemento del catálogo SUNAT.</summary>
public sealed record CatalogItem(string Code, string Description, DateOnly? ValidFrom, DateOnly? ValidUntil);