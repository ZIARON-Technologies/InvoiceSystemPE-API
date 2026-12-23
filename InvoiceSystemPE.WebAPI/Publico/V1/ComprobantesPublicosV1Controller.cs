using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.V1;

/// <summary>
/// API pública v1 para integradores. Requiere una API key limitada a una empresa.
/// </summary>
[Authorize(AuthenticationSchemes = AutenticacionApiKeyHandler.Esquema)]
[Route("api/v1/comprobantes")]
public sealed class ComprobantesPublicosV1Controller(IComprobantesService comprobantes) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>
    /// Emite una factura, boleta o nota electrónica. La clave de idempotencia es obligatoria para los reintentos.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [Authorize(Policy = PermisosApiPublica.Emision)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<ComprobanteDetalle>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken)
    {
        var response = await comprobantes.EmitirPublicoAsync(EmpresaActual, datos, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status201Created, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Consulta un comprobante perteneciente a la empresa asociada a la API key.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    [ProducesResponseType<ApiResponse<ComprobanteDetalle>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await comprobantes.ObtenerAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el XML firmado de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>XML firmado, si está disponible.</returns>
    [HttpGet("{idPublico:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await comprobantes.DescargarXmlAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Contenido, response.Value.TipoContenido, response.Value.Nombre);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el CDR de SUNAT de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>CDR en formato ZIP, si está disponible.</returns>
    [HttpGet("{idPublico:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await comprobantes.DescargarCdrAsync(idPublico, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Contenido, response.Value.TipoContenido, response.Value.Nombre);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="formato">Formato de representación impresa.</param>
    /// <param name="cancellationToken">Cancela la generación.</param>
    /// <returns>Representación impresa en PDF.</returns>
    [HttpGet("{idPublico:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        var response = await comprobantes.GenerarPdfAsync(idPublico, formato, cancellationToken);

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