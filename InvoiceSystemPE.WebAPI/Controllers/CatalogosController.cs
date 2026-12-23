using InvoiceSystemPE.Application.Catalogos;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta de los catálogos de SUNAT (tablas maestras). Solo lectura.
/// </summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public class CatalogosController(ICatalogosConsultaService catalogos) : ControllerBase
{
    /// <summary>
    /// Devuelve un catálogo del Anexo 8 con sus códigos vigentes y activos.
    /// </summary>
    /// <param name="numero">Número del catálogo con dos dígitos: 01, 07, 51…</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{numero}")]
    [ProducesResponseType<ApiResponse<CatalogoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(string numero, CancellationToken cancellationToken)
    {
        var response = await catalogos.ObtenerAsync(numero, cancellationToken);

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