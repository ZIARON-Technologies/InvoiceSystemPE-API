using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Casos de uso de las empresas de una cuenta.
/// </summary>
public interface ICompanyService
{
    /// <summary>Consulta un RUC en el padrón de SUNAT para autocompletar el registro de la empresa.</summary>
    /// <param name="ruc">RUC de 11 dígitos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los datos del RUC.</returns>
    Task<ApiResponse<CompanyRucQuery>> QueryRucAsync(string ruc, CancellationToken cancellationToken = default);
    /// <summary>
    /// Registra una empresa en la cuenta del usuario, que queda como su administrador.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyDetail>> RegisterAsync(Guid userPublicId, CompanyData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyDetail>> GetAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyDetail>> UpdateAsync(int companyId, CompanyData data, CancellationToken cancellationToken = default);

    /// <summary>Da de baja el propio acceso sin eliminar los documentos históricos de la empresa.</summary>
    Task<ApiResponse<bool>> ExitAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Desactiva globalmente una empresa. Solo la persona propietaria de la cuenta puede hacerlo.</summary>
    Task<ApiResponse<bool>> DeactivateAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default);
}