namespace InvoiceSystemPE.Application.Catalogs;

/// <summary>Resultado de la validación de un producto.</summary>
public sealed record ProductValidation(string Code, bool IsValid, string Description);