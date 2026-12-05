using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta de los catálogos de SUNAT (tablas maestras). Solo lectura.
/// </summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public class CatalogosController(ICatalogosSunat catalogos) : ControllerBase
{
    /// <summary>
    /// Devuelve un catálogo del Anexo 8 con sus códigos vigentes y activos.
    /// </summary>
    /// <param name="numero">Número del catálogo con dos dígitos: 01, 07, 51…</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{numero}")]
    public async Task<IActionResult> Obtener(string numero, CancellationToken cancellationToken)
    {
        var catalogo = await catalogos.ObtenerAsync(numero, cancellationToken);
        if (catalogo is null)
        {
            return NotFound(new ProblemDetails { Title = $"No existe el catálogo SUNAT N.° {numero}.", Status = StatusCodes.Status404NotFound });
        }

        return Ok(new
        {
            catalogo.Numero,
            catalogo.Nombre,
            Items = catalogo.Items.Select(i => new { i.Codigo, i.Descripcion, i.VigenteDesde, i.VigenteHasta })
        });
    }
}