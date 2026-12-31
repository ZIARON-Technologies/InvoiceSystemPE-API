namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Datos de una empresa para el panel.
/// </summary>
public sealed record CompanyDetail(
    Guid PublicId,
    string Ruc,
    string LegalName,
    string TradeName,
    string Address,
    string Neighborhood,
    string Ubigeo,
    string Department,
    string Province,
    string District,
    string Email,
    string Phone,
    string Environment,
    bool CompleteSettings,
    string DetractionAccount);