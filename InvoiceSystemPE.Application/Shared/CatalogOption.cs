namespace InvoiceSystemPE.Application.Shared;

/// <summary>Opción de catálogo identificada por código y nombre.</summary>
/// <param name="Code">Código de la opción.</param>
/// <param name="Name">Nombre visible de la opción.</param>
public sealed record CatalogOption(string Code, string Name);