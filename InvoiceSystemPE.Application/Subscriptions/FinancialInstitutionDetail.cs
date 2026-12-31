namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Entidad financiera disponible para la revisión de transferencias.</summary>
/// <param name="PublicId">Identificador público.</param>
/// <param name="Code">Código estable.</param>
/// <param name="Name">Nombre visible.</param>
/// <param name="Active">Indica si se puede usar para nuevas revisiones.</param>
public sealed record FinancialInstitutionDetail(Guid PublicId, string Code, string Name, bool Active);