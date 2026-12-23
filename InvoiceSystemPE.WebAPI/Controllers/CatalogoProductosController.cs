using InvoiceSystemPE.Application.Catalogos;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de productos del catálogo SUNAT.</summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public sealed class CatalogoProductosController(ICatalogosConsultaService catalogos) : ControllerBase
{
    /// <summary>
    /// Busca códigos de producto SUNAT (catálogo 25) por texto o por inicio de código.
    /// </summary>
    /// <param name="texto">Parte de la descripción ("arroz", "servicio de taxi") o los primeros dígitos del código.</param>
    /// <param name="maximo">Cantidad máxima de resultados (1 a 100).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("productos")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ProductoCatalogo>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarProductos([FromQuery] string texto, [FromQuery] int maximo = 20, CancellationToken cancellationToken = default)
    {
        var response = await catalogos.BuscarProductosAsync(texto, maximo, cancellationToken);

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
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("productos/{codigo}")]
    [ProducesResponseType<ApiResponse<ValidacionProducto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidarProducto(string codigo, CancellationToken cancellationToken)
    {
        var response = await catalogos.ValidarProductoAsync(codigo, cancellationToken);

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