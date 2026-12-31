using InvoiceSystemPE.Application.Shared;
namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Registra y consulta las credenciales SUNAT de la empresa (usuario SOL y certificado digital), siempre cifradas.
/// </summary>
public interface ICompanyCredentialService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyCredentialDetail>> GetAsync(int companyId, CancellationToken ct = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyCredentialDetail>> SaveAsync(int companyId, CompanyCredentialData data, CancellationToken ct = default);
}