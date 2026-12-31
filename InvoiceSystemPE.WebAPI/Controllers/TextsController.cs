using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Application.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Idiomas y textos de la aplicación (decisión 29). No requieren sesión: la pantalla de inicio de sesión también
/// muestra textos. Los textos se editan en la base y se ven en un minuto, sin desplegar.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api")]
public class TextsController(ITextService service) : ControllerBase
{
    /// <summary>
    /// Idiomas disponibles, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas activos.</returns>
    [HttpGet("languages")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<LanguageOption>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLanguages(CancellationToken cancellationToken)
    {
        return Ok(await service.GetLanguagesAsync(cancellationToken));
    }

    /// <summary>
    /// Textos de un área en un idioma, con su versión como ETag: si el cliente ya la tiene, responde 304.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma ("es-PE", "en-US").</param>
    /// <param name="area">Área de los textos: <c>ui</c> (por defecto), <c>api</c> o <c>email</c>.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos del idioma.</returns>
    [HttpGet("texts/{language}")]
    [ProducesResponseType<ApiResponse<TextCollection>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ApiResponse<TextCollection>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTexts(string language, [FromQuery] string area, CancellationToken cancellationToken)
    {
        var response = await service.GetTextsAsync(language, area, cancellationToken);
        if (!response.Status)
        {
            return StatusCode(response.HttpStatusCode, response);
        }

        var etag = new EntityTagHeaderValue($"\"{response.Value.Version}\"");
        if (Request.GetTypedHeaders().IfNoneMatch.Any(tag => tag.Compare(etag, useStrongComparison: false)))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        Response.GetTypedHeaders().ETag = etag;
        Response.Headers.CacheControl = "no-cache";

        return Ok(response);
    }
}