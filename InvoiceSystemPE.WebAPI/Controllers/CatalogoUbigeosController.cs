using InvoiceSystemPE.Application.Catalogos;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de ubigeos del Perú.</summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public sealed class CatalogoUbigeosController(ICatalogosConsultaService catalogos) : ControllerBase
{
    /// <summary>
    /// Busca distritos del Perú (ubigeo del INEI) por nombre o por código.
    /// </summary>
    /// <param name="buscar">Parte del nombre del distrito, provincia o departamento ("miraflores"), o el inicio del código.</param>
    /// <param name="maximo">Cantidad máxima de resultados (1 a 50).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("ubigeos")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UbigeoCatalogo>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarUbigeos([FromQuery] string buscar, [FromQuery] int maximo = 15, CancellationToken cancellationToken = default)
    {
        var response = await catalogos.BuscarUbigeosAsync(buscar, maximo, cancellationToken);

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