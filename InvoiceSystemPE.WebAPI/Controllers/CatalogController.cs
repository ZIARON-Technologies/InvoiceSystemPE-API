using InvoiceSystemPE.Application.Catalogs;
using InvoiceSystemPE.Application.Shared;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta de los catálogos de SUNAT (tablas maestras). Solo lectura.
/// </summary>
[ApiController]
[Authorize]
[Route("api/catalogs")]
public class CatalogController(ICatalogQueryService catalogs) : ControllerBase
{
    /// <summary>
    /// Devuelve un catálogo del Anexo 8 con sus códigos vigentes y activos.
    /// </summary>
    /// <param name="number">Número del catálogo con dos dígitos: 01, 07, 51…</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{number}")]
    [ProducesResponseType<ApiResponse<CatalogDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(string number, CancellationToken cancellationToken)
    {
        var response = await catalogs.GetAsync(number, cancellationToken);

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