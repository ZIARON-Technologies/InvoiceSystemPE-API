using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.V1;

/// <summary>API pública v1 para emitir, consultar y descargar GRE con una API key de la empresa.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = AutenticacionApiKeyHandler.Esquema)]
[Route("api/v1/guias-remision")]
public sealed class GuiasRemisionPublicasV1Controller(IGuiasRemisionService guias) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>Crea una GRE en borrador; exige una clave de idempotencia para sus reintentos.</summary>
    [HttpPost]
    [Authorize(Policy = PermisosApiPublica.Emision)]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Crear(DatosGuiaRemision datos, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(datos?.ClaveIdempotencia))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["claveIdempotencia"] = ["Proporciona una clave única para identificar esta guía y sus reintentos."] }));
        }

        return Responder(await guias.CrearAsync(EmpresaActual, datos, cancellationToken), guia => StatusCode(StatusCodes.Status201Created, guia));
    }

    /// <summary>Envía una GRE a SUNAT o consulta el CDR de su ticket pendiente.</summary>
    [HttpPost("{idPublico:guid}/enviar")]
    [Authorize(Policy = PermisosApiPublica.Emision)]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Enviar(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.EnviarAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Consulta el detalle de una GRE asociada a la API key.</summary>
    [HttpGet("{idPublico:guid}")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.ObtenerAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Descarga el XML firmado de una GRE.</summary>
    [HttpGet("{idPublico:guid}/xml")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarXmlAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Descarga el CDR ZIP de una GRE cuando SUNAT ya lo generó.</summary>
    [HttpGet("{idPublico:guid}/cdr")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarCdrAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm con QR de una GRE.</summary>
    [HttpGet("{idPublico:guid}/pdf")]
    [Authorize(Policy = PermisosApiPublica.Consulta)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        return Responder(await guias.GenerarPdfAsync(idPublico, formato, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }
}