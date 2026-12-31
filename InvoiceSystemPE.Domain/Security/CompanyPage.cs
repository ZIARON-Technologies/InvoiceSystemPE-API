namespace InvoiceSystemPE.Domain.Security;

/// <summary>
/// Una página de empresas del usuario y el total de coincidencias.
/// </summary>
public sealed record CompanyPage(IReadOnlyList<CompanyAccess> Items, int Total);