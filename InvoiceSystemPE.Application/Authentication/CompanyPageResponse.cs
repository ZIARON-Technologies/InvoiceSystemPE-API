namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Página de empresas visibles para el usuario.</summary>
public sealed record CompanyPageResponse(IReadOnlyList<CompanyResponse> Items, int Total);