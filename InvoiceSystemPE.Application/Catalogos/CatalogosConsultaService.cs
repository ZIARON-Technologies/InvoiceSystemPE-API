using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Catalogos;

/// <summary>Producto del catálogo SUNAT.</summary>
public sealed record ProductoCatalogo(string Codigo, string Descripcion);

/// <summary>Resultado de la validación de un producto.</summary>
public sealed record ValidacionProducto(string Codigo, bool EsValido, string Descripcion);

/// <summary>Ubigeo con sus nombres geográficos.</summary>
public sealed record UbigeoCatalogo(string Codigo, string Departamento, string Provincia, string Distrito);

/// <summary>Código y vigencia de un elemento del catálogo SUNAT.</summary>
public sealed record ItemCatalogo(string Codigo, string Descripcion, DateOnly? VigenteDesde, DateOnly? VigenteHasta);

/// <summary>Catálogo SUNAT con sus elementos vigentes.</summary>
public sealed record CatalogoDetalle(string Numero, string Nombre, IEnumerable<ItemCatalogo> Items);

/// <summary>Consultas de los catálogos de productos y ubicaciones.</summary>
public interface ICatalogosConsultaService
{
    /// <summary>Consulta un catálogo SUNAT por su número.</summary>
    Task<ApiResponse<CatalogoDetalle>> ObtenerAsync(string numero, CancellationToken cancellationToken);

    /// <summary>Busca productos del catálogo SUNAT.</summary>
    Task<ApiResponse<IReadOnlyList<ProductoCatalogo>>> BuscarProductosAsync(string texto, int maximo, CancellationToken cancellationToken);

    /// <summary>Consulta la validez y descripción de un producto.</summary>
    Task<ApiResponse<ValidacionProducto>> ValidarProductoAsync(string codigo, CancellationToken cancellationToken);

    /// <summary>Busca ubicaciones geográficas.</summary>
    Task<ApiResponse<IReadOnlyList<UbigeoCatalogo>>> BuscarUbigeosAsync(string buscar, int maximo, CancellationToken cancellationToken);
}

/// <summary>Aplica las reglas de consulta de los catálogos.</summary>
public sealed class CatalogosConsultaService(IProductosSunat productos, IUbigeos ubigeos, ICatalogosSunat catalogos) : ICatalogosConsultaService
{
    /// <inheritdoc />
    public async Task<ApiResponse<CatalogoDetalle>> ObtenerAsync(string numero, CancellationToken cancellationToken)
    {
        var catalogo = await catalogos.ObtenerAsync(numero, cancellationToken);
        if (catalogo is null)
        {
            return ApiResponse<CatalogoDetalle>.NotFound(AppResponseMessages.PublicApi.SunatCatalogNotFound(numero), AppResponseCodes.Messages.PublicApi.SunatCatalogNotFound);
        }

        var resultado = new CatalogoDetalle(catalogo.Numero, catalogo.Nombre, catalogo.Items.Select(i => new ItemCatalogo(i.Codigo, i.Descripcion, i.VigenteDesde, i.VigenteHasta)));
        return ApiResponse<CatalogoDetalle>.Ok(resultado, AppResponseMessages.EndpointOperations.CatalogosObtener, AppResponseCodes.Messages.EndpointOperations.CatalogosObtener);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ProductoCatalogo>>> BuscarProductosAsync(string texto, int maximo, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < 3)
        {
            return new ApiResponse<IReadOnlyList<ProductoCatalogo>>(false, null, AppResponseMessages.Error.SearchTextTooShort, "400", messageCode: AppResponseCodes.Messages.Error.SearchTextTooShort);
        }

        var resultados = await productos.BuscarAsync(texto, maximo, cancellationToken);
        return ApiResponse<IReadOnlyList<ProductoCatalogo>>.Ok([.. resultados.Select(r => new ProductoCatalogo(r.Key, r.Value))], AppResponseMessages.EndpointOperations.CatalogoProductosBuscarProductos, AppResponseCodes.Messages.EndpointOperations.CatalogoProductosBuscarProductos);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ValidacionProducto>> ValidarProductoAsync(string codigo, CancellationToken cancellationToken)
    {
        var resultado = new ValidacionProducto(codigo, await productos.EsValidoAsync(codigo, cancellationToken), await productos.DescripcionAsync(codigo, cancellationToken));
        return ApiResponse<ValidacionProducto>.Ok(resultado, AppResponseMessages.EndpointOperations.CatalogoProductosValidarProducto, AppResponseCodes.Messages.EndpointOperations.CatalogoProductosValidarProducto);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<UbigeoCatalogo>>> BuscarUbigeosAsync(string buscar, int maximo, CancellationToken cancellationToken)
    {
        IReadOnlyList<UbigeoCatalogo> resultados = [];
        if (!string.IsNullOrWhiteSpace(buscar) && buscar.Trim().Length >= 2)
        {
            var encontrados = await ubigeos.BuscarAsync(buscar, Math.Clamp(maximo, 1, 50), cancellationToken);
            resultados = [.. encontrados.Select(u => new UbigeoCatalogo(u.Codigo, u.Departamento, u.Provincia, u.Distrito))];
        }

        return ApiResponse<IReadOnlyList<UbigeoCatalogo>>.Ok(resultados, AppResponseMessages.EndpointOperations.CatalogoUbigeosBuscarUbigeos, AppResponseCodes.Messages.EndpointOperations.CatalogoUbigeosBuscarUbigeos);
    }
}