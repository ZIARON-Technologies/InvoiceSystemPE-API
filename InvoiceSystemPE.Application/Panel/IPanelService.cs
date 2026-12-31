using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Indicadores y reportes de ventas de la empresa activa.</summary>
public interface IPanelService
{
    /// <summary>Obtiene los indicadores operativos de la empresa activa.</summary>
    Task<ApiResponse<CompanyPanel>> GetCompanyAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene la vista central de todas las empresas permitidas para el usuario.</summary>
    Task<ApiResponse<IReadOnlyList<CompanyPanelSummary>>> GetMulticompanyAsync(Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene ventas de un período para visualizar o exportar.</summary>
    Task<ApiResponse<SaleReport>> GetSaleReportAsync(int companyId, DateOnly from, DateOnly until, SaleReportFilter filter = null, CancellationToken cancellationToken = default);

    /// <summary>Genera un CSV UTF-8 que Excel puede abrir, sin introducir una dependencia de licencia comercial.</summary>
    Task<ApiResponse<ReportFile>> ExportSalesAsync(int companyId, DateOnly from, DateOnly until, SaleReportFilter filter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) de un mes.
    /// </summary>
    Task<ApiResponse<ReportFile>> ExportSireAsync(int companyId, DateOnly from, DateOnly until, CancellationToken cancellationToken = default);
}