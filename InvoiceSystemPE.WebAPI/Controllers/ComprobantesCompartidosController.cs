using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comprobantes;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta pública limitada a un token temporal creado para compartir un comprobante.</summary>
[AllowAnonymous]
[ApiController]
[Route("api/publico/comprobantes")]
public sealed class ComprobantesCompartidosController(ICompartirComprobantesService compartir) : ControllerBase
{
    /// <summary>Obtiene datos mínimos de un comprobante compartido válido, sin exponer datos del cliente.</summary>
    /// <param name="token">Token opaco del enlace compartido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos que la pantalla pública puede mostrar.</returns>
    [HttpGet("{token}")]
    [ProducesResponseType<ApiResponse<ComprobanteCompartidoPublico>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(string token, CancellationToken cancellationToken)
    {
        var resultado = await compartir.ObtenerPublicoAsync(token, cancellationToken);
        if (resultado.Status)
        {
            return Ok(resultado);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>Descarga la representación impresa PDF A4 de un comprobante compartido válido.</summary>
    /// <param name="token">Token opaco del enlace compartido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Archivo PDF.</returns>
    [HttpGet("{token}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarPdf(string token, CancellationToken cancellationToken)
    {
        var resultado = await compartir.DescargarPdfPublicoAsync(token, cancellationToken);
        if (resultado.Status)
        {
            return File(resultado.Value.Contenido, resultado.Value.TipoContenido, resultado.Value.Nombre);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }
}