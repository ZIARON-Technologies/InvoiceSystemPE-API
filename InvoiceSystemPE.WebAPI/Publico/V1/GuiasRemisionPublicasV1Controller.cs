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
    /// <summary>Crea una GRE remitente o transportista en borrador para la empresa de la API key.</summary>
    [HttpPost]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Crear(DatosGuiaRemision datos, CancellationToken cancellationToken)
    {
        return Responder(await guias.CrearAsync(EmpresaActual, datos, cancellationToken), guia => StatusCode(StatusCodes.Status201Created, guia));
    }

    /// <summary>Envía una GRE a SUNAT o consulta el CDR de su ticket pendiente.</summary>
    [HttpPost("{idPublico:guid}/enviar")]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Enviar(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.EnviarAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Consulta el detalle de una GRE asociada a la API key.</summary>
    [HttpGet("{idPublico:guid}")]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.ObtenerAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Descarga el XML firmado de una GRE.</summary>
    [HttpGet("{idPublico:guid}/xml")]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarXmlAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Descarga el CDR ZIP de una GRE cuando SUNAT ya lo generó.</summary>
    [HttpGet("{idPublico:guid}/cdr")]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarCdrAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Genera el PDF A4 o ticket de 80 mm con QR de una GRE.</summary>
    [HttpGet("{idPublico:guid}/pdf")]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        return Responder(await guias.GenerarPdfAsync(idPublico, formato, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }
}