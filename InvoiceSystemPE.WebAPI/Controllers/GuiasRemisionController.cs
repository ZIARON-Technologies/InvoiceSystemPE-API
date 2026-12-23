using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Guías de Remisión Electrónicas remitente y transportista de la empresa activa.
/// </summary>
[Authorize]
[Route("api/guias-remision")]
public class GuiasRemisionController(IGuiasRemisionService guias) : ApiController
{
    /// <summary>Crea una guía en borrador con los bienes y datos del traslado.</summary>
    [HttpPost]
    [RequierePermiso(Permisos.ComprobantesEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(DatosGuiaRemision datos, CancellationToken cancellationToken)
    {
        var operationResponse = await guias.CrearAsync(EmpresaActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las guías de remisión de la empresa activa.</summary>
    [HttpGet]
    [RequierePermiso(Permisos.ComprobantesVer)]
#pragma warning disable S107
    [ProducesResponseType<ApiResponse<Pagina<GuiaRemisionResumen>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Buscar([FromQuery] TipoGuiaRemision? tipo, [FromQuery] EstadoGuiaRemision? estado, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string buscar, [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
#pragma warning restore S107
    {
        var response = await guias.BuscarAsync(tipo, estado, desde, hasta, buscar, pagina, tamano, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Obtiene el detalle y los bienes trasladados de una guía.</summary>
    [HttpGet("{idPublico:guid}")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await guias.ObtenerAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Firma y envía la GRE a SUNAT mediante el servicio REST configurado.</summary>
    /// <param name="idPublico">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Cancela el envío.</param>
    /// <returns>La guía con su estado actualizado.</returns>
    [HttpPost("{idPublico:guid}/enviar")]
    [RequierePermiso(Permisos.ComprobantesEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Enviar(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await guias.EnviarAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga el XML firmado de la guía de remisión.</summary>
    [HttpGet("{idPublico:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await guias.DescargarXmlAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga el CDR ZIP devuelto por SUNAT para la guía.</summary>
    [HttpGet("{idPublico:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await guias.DescargarCdrAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Genera la representación impresa A4 o ticket de 80 mm con código QR.</summary>
    [HttpGet("{idPublico:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        var operationResponse = await guias.GenerarPdfAsync(idPublico, formato, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}