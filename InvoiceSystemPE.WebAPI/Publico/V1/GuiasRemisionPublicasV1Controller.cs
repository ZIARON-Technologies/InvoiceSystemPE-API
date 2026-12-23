using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.V1;

/// <summary>API pública v1 para emitir, consultar y descargar GRE con una API key de la empresa.</summary>
[Authorize(AuthenticationSchemes = AutenticacionApiKeyHandler.Esquema)]
[Route("api/v1/guias-remision")]
public sealed class GuiasRemisionPublicasV1Controller(IGuiasRemisionService guias) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>Crea una GRE en borrador; exige una clave de idempotencia para sus reintentos.</summary>
    [HttpPost]
    [Authorize(Policy = PermisosApiPublica.Emision)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(DatosGuiaRemision datos, CancellationToken cancellationToken)
    {
        var response = await guias.CrearPublicoAsync(EmpresaActual, datos, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status201Created, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Envía una GRE a SUNAT o consulta el CDR de su ticket pendiente.</summary>
    [HttpPost("{idPublico:guid}/enviar")]
    [Authorize(Policy = PermisosApiPublica.Emision)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Enviar(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await guias.EnviarAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Consulta el detalle de una GRE asociada a la API key.</summary>
    [HttpGet("{idPublico:guid}")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    [ProducesResponseType<ApiResponse<GuiaRemisionDetalle>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await guias.ObtenerAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el XML firmado de una GRE.</summary>
    [HttpGet("{idPublico:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await guias.DescargarXmlAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Contenido, response.Value.TipoContenido, response.Value.Nombre);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el CDR ZIP de una GRE cuando SUNAT ya lo generó.</summary>
    [HttpGet("{idPublico:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await guias.DescargarCdrAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Contenido, response.Value.TipoContenido, response.Value.Nombre);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm con QR de una GRE.</summary>
    [HttpGet("{idPublico:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        var response = await guias.GenerarPdfAsync(idPublico, formato, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Contenido, response.Value.TipoContenido, response.Value.Nombre);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}