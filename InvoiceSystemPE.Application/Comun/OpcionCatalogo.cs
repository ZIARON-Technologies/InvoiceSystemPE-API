namespace InvoiceSystemPE.Application.Comun;

/// <summary>Opción de catálogo identificada por código y nombre.</summary>
/// <param name="Codigo">Código de la opción.</param>
/// <param name="Nombre">Nombre visible de la opción.</param>
public sealed record OpcionCatalogo(string Codigo, string Nombre);