using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Catalogs;

/// <summary>Consultas de los catálogos de productos y ubicaciones.</summary>
public interface ICatalogQueryService
{
    /// <summary>Consulta un catálogo SUNAT por su número.</summary>
    Task<ApiResponse<CatalogDetail>> GetAsync(string number, CancellationToken cancellationToken);

    /// <summary>Busca productos del catálogo SUNAT.</summary>
    Task<ApiResponse<IReadOnlyList<CatalogProduct>>> SearchProductsAsync(string text, int max, CancellationToken cancellationToken);

    /// <summary>Consulta la validez y descripción de un producto.</summary>
    Task<ApiResponse<ProductValidation>> ValidateProductAsync(string code, CancellationToken cancellationToken);

    /// <summary>Busca ubicaciones geográficas.</summary>
    Task<ApiResponse<IReadOnlyList<UbigeoCatalogEntry>>> SearchUbigeosAsync(string search, int max, CancellationToken cancellationToken);
}