namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Cambio de nombre y disponibilidad de una entidad financiera.</summary>
/// <param name="Name">Nombre visible.</param>
/// <param name="Active">Indica si admite nuevas revisiones.</param>
public sealed record FinancialInstitutionUpdate(string Name, bool? Active);