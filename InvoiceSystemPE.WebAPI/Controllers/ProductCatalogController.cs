using InvoiceSystemPE.Application.Catalogs;
using InvoiceSystemPE.Application.Shared;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de productos del catálogo SUNAT.</summary>
[ApiController]
[Authorize]
[Route("api/catalogs")]
public sealed class ProductCatalogController(ICatalogQueryService catalogs) : ControllerBase
{
    /// <summary>
    /// Busca códigos de producto SUNAT (catálogo 25) por texto o por inicio de código.
    /// </summary>
    /// <param name="text">Parte de la descripción ("arroz", "servicio de taxi") o los primeros dígitos del código.</param>
    /// <param name="max">Cantidad máxima de resultados (1 a 100).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("products")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CatalogProduct>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchProducts([FromQuery] string text, [FromQuery] int max = 20, CancellationToken cancellationToken = default)
    {
        var response = await catalogs.SearchProductsAsync(text, max, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Indica si un código de producto SUNAT es válido para enviarlo en un comprobante.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("products/{code}")]
    [ProducesResponseType<ApiResponse<ProductValidation>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateProduct(string code, CancellationToken cancellationToken)
    {
        var response = await catalogs.ValidateProductAsync(code, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}