using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.WebAPI.Public.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Public.V1;

/// <summary>API pública v1 para emitir, consultar y descargar GRE con una API key de la empresa.</summary>
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationHandler.Schema)]
[Route("api/v1/despatch-advices")]
public sealed class PublicDespatchAdvicesV1Controller(IDespatchAdviceService despatchAdvices) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>Crea una GRE en borrador; exige una clave de idempotencia para sus reintentos.</summary>
    [HttpPost]
    [Authorize(Policy = PublicApiPermissions.Issuance)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(DespatchAdviceData data, CancellationToken cancellationToken)
    {
        var response = await despatchAdvices.CreatePublicAsync(CurrentCompany, data, cancellationToken);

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
    [HttpPost("{publicId:guid}/send")]
    [Authorize(Policy = PublicApiPermissions.Issuance)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Send(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await despatchAdvices.SendAsync(publicId, cancellationToken);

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
    [HttpGet("{publicId:guid}")]
    [Authorize(Policy = PublicApiPermissions.Query)]
    [ProducesResponseType<ApiResponse<DespatchAdviceDetail>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await despatchAdvices.GetAsync(publicId, cancellationToken);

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
    [HttpGet("{publicId:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> DownloadXml(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await despatchAdvices.DownloadXmlAsync(publicId, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Content, response.Value.ContentType, response.Value.Name);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el CDR ZIP de una GRE cuando SUNAT ya lo generó.</summary>
    [HttpGet("{publicId:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> DownloadCdr(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await despatchAdvices.DownloadCdrAsync(publicId, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Content, response.Value.ContentType, response.Value.Name);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm con QR de una GRE.</summary>
    [HttpGet("{publicId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> GeneratePdf(Guid publicId, [FromQuery] DocumentPdfFormat format = DocumentPdfFormat.A4, CancellationToken cancellationToken = default)
    {
        var response = await despatchAdvices.GeneratePdfAsync(publicId, format, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Content, response.Value.ContentType, response.Value.Name);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}