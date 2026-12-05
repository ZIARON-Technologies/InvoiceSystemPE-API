using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta de productos del catálogo SUNAT.</summary>
[ApiController]
[Authorize]
[Route("api/catalogos")]
public sealed class CatalogoProductosController(IProductosSunat productos) : ControllerBase
{
    /// <summary>
    /// Busca códigos de producto SUNAT (catálogo 25) por texto o por inicio de código.
    /// </summary>
    /// <param name="texto">Parte de la descripción ("arroz", "servicio de taxi") o los primeros dígitos del código.</param>
    /// <param name="maximo">Cantidad máxima de resultados (1 a 100).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("productos")]
    public async Task<IActionResult> BuscarProductos([FromQuery] string texto, [FromQuery] int maximo = 20, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < 3)
        {
            return BadRequest(new ProblemDetails { Title = "Escriba al menos 3 caracteres para buscar.", Status = StatusCodes.Status400BadRequest });
        }

        var resultados = await productos.BuscarAsync(texto, maximo, cancellationToken);

        return Ok(resultados.Select(r => new { Codigo = r.Key, Descripcion = r.Value }));
    }

    /// <summary>
    /// Indica si un código de producto SUNAT es válido para enviarlo en un comprobante.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("productos/{codigo}")]
    public async Task<IActionResult> ValidarProducto(string codigo, CancellationToken cancellationToken)
    {
        return Ok(new
        {
            Codigo = codigo,
            EsValido = await productos.EsValidoAsync(codigo, cancellationToken),
            Descripcion = await productos.DescripcionAsync(codigo, cancellationToken)
        });
    }
}