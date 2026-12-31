namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos para crear una entidad financiera de plataforma.</summary>
/// <param name="Code">Código estable y único, con letras, números o guiones.</param>
/// <param name="Name">Nombre visible de la entidad.</param>
public sealed record FinancialInstitutionRequest(string Code, string Name);