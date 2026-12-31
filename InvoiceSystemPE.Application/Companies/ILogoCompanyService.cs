using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Companies;

/// <summary>Logo de la empresa activa: se muestra en el PDF A4 y en el ticket.</summary>
public interface ILogoCompanyService
{
    /// <summary>Logo actual; con contenido vacío si la empresa no tiene.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El logo.</returns>
    Task<ApiResponse<CompanyLogo>> GetAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Guarda (o reemplaza) el logo.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="logo">Imagen PNG o JPG en Base64, de hasta 500 KB.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El logo guardado.</returns>
    Task<ApiResponse<CompanyLogo>> SaveAsync(int companyId, CompanyLogo logo, CancellationToken cancellationToken = default);

    /// <summary>Quita el logo: los PDF salen sin él.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> al quitarlo.</returns>
    Task<ApiResponse<bool>> RemoveAsync(int companyId, CancellationToken cancellationToken = default);
}