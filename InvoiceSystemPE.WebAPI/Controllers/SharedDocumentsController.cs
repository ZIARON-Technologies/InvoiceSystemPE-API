using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta pública limitada a un token temporal creado para compartir un comprobante.</summary>
[AllowAnonymous]
[ApiController]
[Route("api/public/documents")]
public sealed class SharedDocumentsController(IDocumentSharingService share) : ControllerBase
{
    /// <summary>Obtiene datos mínimos de un comprobante compartido válido, sin exponer datos del cliente.</summary>
    /// <param name="token">Token opaco del enlace compartido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos que la pantalla pública puede mostrar.</returns>
    [HttpGet("{token}")]
    [ProducesResponseType<ApiResponse<PublicSharedDocument>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string token, CancellationToken cancellationToken)
    {
        var result = await share.GetPublicAsync(token, cancellationToken);
        if (result.Status)
        {
            return Ok(result);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>Descarga la representación impresa PDF A4 de un comprobante compartido válido.</summary>
    /// <param name="token">Token opaco del enlace compartido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Archivo PDF.</returns>
    [HttpGet("{token}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadPdf(string token, CancellationToken cancellationToken)
    {
        var result = await share.DownloadPublicPdfAsync(token, cancellationToken);
        if (result.Status)
        {
            return File(result.Value.Content, result.Value.ContentType, result.Value.Name);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }
}