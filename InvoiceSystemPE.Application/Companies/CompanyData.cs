namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Datos de la empresa que se pueden registrar o editar. El RUC no se edita.
/// </summary>
public sealed record CompanyData(
    string Ruc,
    string LegalName,
    string TradeName,
    string Address,
    string Neighborhood,
    string Ubigeo,
    string Email,
    string Phone,
    string DetractionAccount = null);