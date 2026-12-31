using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.WebAPI.Public.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Public.V1;

/// <summary>
/// API pública v1 para integradores. Requiere una API key limitada a una empresa.
/// </summary>
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationHandler.Schema)]
[Route("api/v1/documents")]
public sealed class PublicDocumentsV1Controller(IDocumentService documents) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>
    /// Emite una factura, boleta o nota electrónica. La clave de idempotencia es obligatoria para los reintentos.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [Authorize(Policy = PublicApiPermissions.Issuance)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DocumentDetail>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Issue(IssuanceData data, CancellationToken cancellationToken)
    {
        var response = await documents.IssuePublicAsync(CurrentCompany, data, cancellationToken);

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
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}")]
    [Authorize(Policy = PublicApiPermissions.Query)]
    [ProducesResponseType<ApiResponse<DocumentDetail>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await documents.GetAsync(publicId, cancellationToken);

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
    /// <param name="publicId">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>XML firmado, si está disponible.</returns>
    [HttpGet("{publicId:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> DownloadXml(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await documents.DownloadXmlAsync(publicId, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Content, response.Value.ContentType, response.Value.Name);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Descarga el CDR de SUNAT de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="publicId">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>CDR en formato ZIP, si está disponible.</returns>
    [HttpGet("{publicId:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> DownloadCdr(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await documents.DownloadCdrAsync(publicId, cancellationToken);

        if (response.Status)
        {
            return File(response.Value.Content, response.Value.ContentType, response.Value.Name);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="publicId">Identificador público del comprobante.</param>
    /// <param name="format">Formato de representación impresa.</param>
    /// <param name="cancellationToken">Cancela la generación.</param>
    /// <returns>Representación impresa en PDF.</returns>
    [HttpGet("{publicId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [Authorize(Policy = PublicApiPermissions.Query)]
    public async Task<IActionResult> GeneratePdf(Guid publicId, [FromQuery] DocumentPdfFormat format = DocumentPdfFormat.A4, CancellationToken cancellationToken = default)
    {
        var response = await documents.GeneratePdfAsync(publicId, format, cancellationToken);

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