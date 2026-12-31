using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Guías de Remisión Electrónicas remitente y transportista de la empresa activa.
/// </summary>
[Authorize]
[Route("api/despatch-advices")]
public class DespatchAdvicesController(IDespatchAdviceService despatchAdvices) : ApiController
{
    /// <summary>Crea una guía en borrador con los bienes y datos del traslado.</summary>
    [HttpPost]
    [RequiresPermission(Permissions.DespatchAdvicesIssue)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(DespatchAdviceData data, CancellationToken cancellationToken)
    {
        var operationResponse = await despatchAdvices.CreateAsync(CurrentCompany, data, cancellationToken);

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
    [RequiresPermission(Permissions.ViewDespatchAdvices)]
#pragma warning disable S107
    [ProducesResponseType<ApiResponse<Page<DespatchAdviceSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] DespatchAdviceType? type, [FromQuery] DespatchAdviceStatus? status, [FromQuery] DateOnly? from, [FromQuery] DateOnly? until, [FromQuery] string search, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
#pragma warning restore S107
    {
        var response = await despatchAdvices.SearchAsync(type, status, from, until, search, page, size, cancellationToken);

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
    [HttpGet("{publicId:guid}")]
    [RequiresPermission(Permissions.ViewDespatchAdvices)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await despatchAdvices.GetAsync(publicId, cancellationToken);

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
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Cancela el envío.</param>
    /// <returns>La guía con su estado actualizado.</returns>
    [HttpPost("{publicId:guid}/send")]
    [RequiresPermission(Permissions.DespatchAdvicesIssue)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Send(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await despatchAdvices.SendAsync(publicId, cancellationToken);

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
    [HttpGet("{publicId:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequiresPermission(Permissions.ViewDespatchAdvices)]
    public async Task<IActionResult> DownloadXml(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await despatchAdvices.DownloadXmlAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga el CDR ZIP devuelto por SUNAT para la guía.</summary>
    [HttpGet("{publicId:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequiresPermission(Permissions.ViewDespatchAdvices)]
    public async Task<IActionResult> DownloadCdr(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await despatchAdvices.DownloadCdrAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Genera la representación impresa A4 o ticket de 80 mm con código QR.</summary>
    [HttpGet("{publicId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequiresPermission(Permissions.ViewDespatchAdvices)]
    public async Task<IActionResult> GeneratePdf(Guid publicId, [FromQuery] DocumentPdfFormat format = DocumentPdfFormat.A4, CancellationToken cancellationToken = default)
    {
        var operationResponse = await despatchAdvices.GeneratePdfAsync(publicId, format, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}