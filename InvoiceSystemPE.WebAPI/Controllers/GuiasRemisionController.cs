using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Guías de Remisión Electrónicas remitente y transportista de la empresa activa.
/// </summary>
[Authorize]
[Route("api/guias-remision")]
public class GuiasRemisionController(IGuiasRemisionService guias) : ApiController
{
    /// <summary>Crea una guía en borrador con los bienes y datos del traslado.</summary>
    [HttpPost]
    [RequierePermiso(Permisos.ComprobantesEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Crear(DatosGuiaRemision datos, CancellationToken cancellationToken)
    {
        return Responder(await guias.CrearAsync(EmpresaActual, datos, cancellationToken), guia => StatusCode(StatusCodes.Status201Created, guia));
    }

    /// <summary>Lista las guías de remisión de la empresa activa.</summary>
    [HttpGet]
    [RequierePermiso(Permisos.ComprobantesVer)]
#pragma warning disable S107
    public async Task<IActionResult> Buscar([FromQuery] TipoGuiaRemision? tipo, [FromQuery] EstadoGuiaRemision? estado, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string buscar, [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
#pragma warning restore S107
    {
        return Ok(await guias.BuscarAsync(tipo, estado, desde, hasta, buscar, pagina, tamano, cancellationToken));
    }

    /// <summary>Obtiene el detalle y los bienes trasladados de una guía.</summary>
    [HttpGet("{idPublico:guid}")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.ObtenerAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Firma y envía la GRE a SUNAT mediante el servicio REST configurado.</summary>
    /// <param name="idPublico">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Cancela el envío.</param>
    /// <returns>La guía con su estado actualizado.</returns>
    [HttpPost("{idPublico:guid}/enviar")]
    [RequierePermiso(Permisos.ComprobantesEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Enviar(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.EnviarAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Descarga el XML firmado de la guía de remisión.</summary>
    [HttpGet("{idPublico:guid}/xml")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarXmlAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Descarga el CDR ZIP devuelto por SUNAT para la guía.</summary>
    [HttpGet("{idPublico:guid}/cdr")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await guias.DescargarCdrAsync(idPublico, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }

    /// <summary>Genera la representación impresa A4 o ticket de 80 mm con código QR.</summary>
    [HttpGet("{idPublico:guid}/pdf")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4, CancellationToken cancellationToken = default)
    {
        return Responder(await guias.GenerarPdfAsync(idPublico, formato, cancellationToken), archivo => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre));
    }
}