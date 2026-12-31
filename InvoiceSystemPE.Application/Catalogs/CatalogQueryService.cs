using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Catalogs;

/// <summary>Aplica las reglas de consulta de los catálogos.</summary>
public sealed class CatalogQueryService(ISunatProductRepository products, IUbigeoRepository ubigeos, ISunatCatalogRepository catalogs) : ICatalogQueryService
{
    /// <summary>Consulta un catálogo SUNAT por su número.</summary>
    public async Task<ApiResponse<CatalogDetail>> GetAsync(string number, CancellationToken cancellationToken)
    {
        var catalog = await catalogs.GetAsync(number, cancellationToken);
        if (catalog is null)
        {
            return ApiResponse<CatalogDetail>.NotFound(AppResponseMessages.PublicApi.SunatCatalogNotFound(number), AppResponseCodes.Messages.PublicApi.SunatCatalogNotFound);
        }

        var result = new CatalogDetail(catalog.Number, catalog.Name, catalog.Items.Select(i => new CatalogItem(i.Code, i.Description, i.ValidFrom, i.ValidUntil)));
        return ApiResponse<CatalogDetail>.Ok(result, AppResponseMessages.EndpointOperations.CatalogsGet, AppResponseCodes.Messages.EndpointOperations.CatalogsGet);
    }

    /// <summary>Busca productos del catálogo SUNAT.</summary>
    public async Task<ApiResponse<IReadOnlyList<CatalogProduct>>> SearchProductsAsync(string text, int max, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 3)
        {
            return new ApiResponse<IReadOnlyList<CatalogProduct>>(false, null, AppResponseMessages.Error.SearchTextTooShort, "400", messageCode: AppResponseCodes.Messages.Error.SearchTextTooShort);
        }

        var results = await products.SearchAsync(text, max, cancellationToken);
        return ApiResponse<IReadOnlyList<CatalogProduct>>.Ok([.. results.Select(r => new CatalogProduct(r.Key, r.Value))], AppResponseMessages.EndpointOperations.CatalogProductsSearchProducts, AppResponseCodes.Messages.EndpointOperations.CatalogProductsSearchProducts);
    }

    /// <summary>Consulta la validez y descripción de un producto.</summary>
    public async Task<ApiResponse<ProductValidation>> ValidateProductAsync(string code, CancellationToken cancellationToken)
    {
        var result = new ProductValidation(code, await products.IsValidAsync(code, cancellationToken), await products.DescriptionAsync(code, cancellationToken));
        return ApiResponse<ProductValidation>.Ok(result, AppResponseMessages.EndpointOperations.CatalogProductsValidateProduct, AppResponseCodes.Messages.EndpointOperations.CatalogProductsValidateProduct);
    }

    /// <summary>Busca ubicaciones geográficas.</summary>
    public async Task<ApiResponse<IReadOnlyList<UbigeoCatalogEntry>>> SearchUbigeosAsync(string search, int max, CancellationToken cancellationToken)
    {
        IReadOnlyList<UbigeoCatalogEntry> results = [];
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length >= 2)
        {
            var foundItems = await ubigeos.SearchAsync(search, Math.Clamp(max, 1, 50), cancellationToken);
            results = [.. foundItems.Select(u => new UbigeoCatalogEntry(u.Code, u.Department, u.Province, u.District))];
        }

        return ApiResponse<IReadOnlyList<UbigeoCatalogEntry>>.Ok(results, AppResponseMessages.EndpointOperations.CatalogUbigeosSearchUbigeos, AppResponseCodes.Messages.EndpointOperations.CatalogUbigeosSearchUbigeos);
    }
}