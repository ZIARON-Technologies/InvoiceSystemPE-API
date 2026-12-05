using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de ubigeos del Perú.</summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public sealed class CatalogoUbigeosController(IUbigeos ubigeos) : ControllerBase
{
    /// <summary>
    /// Busca distritos del Perú (ubigeo del INEI) por nombre o por código.
    /// </summary>
    /// <param name="buscar">Parte del nombre del distrito, provincia o departamento ("miraflores"), o el inicio del código.</param>
    /// <param name="maximo">Cantidad máxima de resultados (1 a 50).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("ubigeos")]
    public async Task<IActionResult> BuscarUbigeos([FromQuery] string buscar, [FromQuery] int maximo = 15, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(buscar) || buscar.Trim().Length < 2)
        {
            return Ok(Array.Empty<object>());
        }

        var resultados = await ubigeos.BuscarAsync(buscar, Math.Clamp(maximo, 1, 50), cancellationToken);

        return Ok(resultados.Select(u => new { u.Codigo, u.Departamento, u.Provincia, u.Distrito }));
    }
}