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
[ApiController]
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
    public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(datos?.ClaveIdempotencia))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["claveIdempotencia"] = ["Proporciona una clave única para identificar esta emisión y sus reintentos."] }));
        }

        return Responder(await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));
    }

    /// <summary>
    /// Consulta un comprobante perteneciente a la empresa asociada a la API key.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await comprobantes.ObtenerAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Descarga el XML firmado de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>XML firmado, si está disponible.</returns>
    [HttpGet("{idPublico:guid}/xml")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await comprobantes.DescargarXmlAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Descarga el CDR de SUNAT de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>CDR en formato ZIP, si está disponible.</returns>
    [HttpGet("{idPublico:guid}/cdr")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await comprobantes.DescargarCdrAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm de un comprobante de la empresa asociada a la clave.</summary>
    /// <param name="idPublico">Identificador público del comprobante.</param>
    /// <param name="formato">Formato de representación impresa.</param>
    /// <param name="cancellationToken">Cancela la generación.</param>
    /// <returns>Representación impresa en PDF.</returns>
    [HttpGet("{idPublico:guid}/pdf")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        return Responder(await comprobantes.GenerarPdfAsync(idPublico, formato, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }
}