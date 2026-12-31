using InvoiceSystemPE.Application.Catalogs;
using InvoiceSystemPE.Application.Shared;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de ubigeos del Perú.</summary>
[ApiController]
[Authorize]
[Route("api/catalogs")]
public sealed class UbigeoCatalogController(ICatalogQueryService catalogs) : ControllerBase
{
    /// <summary>
    /// Busca distritos del Perú (ubigeo del INEI) por nombre o por código.
    /// </summary>
    /// <param name="search">Parte del nombre del distrito, provincia o departamento ("miraflores"), o el inicio del código.</param>
    /// <param name="max">Cantidad máxima de resultados (1 a 50).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("ubigeos")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UbigeoCatalogEntry>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchUbigeos([FromQuery] string search, [FromQuery] int max = 15, CancellationToken cancellationToken = default)
    {
        var response = await catalogs.SearchUbigeosAsync(search, max, cancellationToken);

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