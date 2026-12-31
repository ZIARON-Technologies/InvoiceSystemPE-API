namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Empresa visible en el selector del usuario.</summary>
public sealed record CompanyResponse(Guid PublicId, string Ruc, string LegalName, string Role);