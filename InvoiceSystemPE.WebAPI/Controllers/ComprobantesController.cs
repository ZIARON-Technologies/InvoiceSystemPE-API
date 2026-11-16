using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Comprobantes electrónicos de la empresa activa: emitir, consultar, reenviar y descargar.</summary>
    [Authorize]
    [Route("api/comprobantes")]
    public class ComprobantesController(IComprobantesService comprobantes, ILotesSunatService lotes) : ApiController
    {
        /// <summary>
        /// Emite una factura, boleta o nota electrónica y la envía a SUNAT. Responde 201 con el comprobante y su estado: <c>Aceptado</c>,
        /// <c>AceptadoConObservaciones</c>, <c>Rechazado</c> o <c>ErrorEnvio</c> (si SUNAT no respondió, se reintenta
        /// solo). Con <c>claveIdempotencia</c> repetida devuelve el comprobante ya emitido.
        /// </summary>
        /// <param name="datos">Datos de la venta; el número lo asigna el sistema.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [HttpPost]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken) =>
            Responder(await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));

        /// <summary>Lista paginada, del más reciente al más antiguo.</summary>
        /// <param name="tipoDocumento">01 factura, 03 boleta.</param>
        /// <param name="estado">Estado en SUNAT (Aceptado, Rechazado, ErrorEnvio…).</param>
        /// <param name="desde">Fecha de emisión desde (AAAA-MM-DD).</param>
        /// <param name="hasta">Fecha de emisión hasta (AAAA-MM-DD).</param>
        /// <param name="buscar">Serie-número (F001-25), documento o nombre del cliente.</param>
        /// <param name="pagina">Página, desde 1.</param>
        /// <param name="tamano">Comprobantes por página (máximo 100).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        [HttpGet]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> Buscar([FromQuery] string? tipoDocumento, [FromQuery] EstadoComprobante? estado,
            [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string? buscar,
            [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default) =>
            Ok(await comprobantes.BuscarAsync(new FiltroLista(tipoDocumento, estado, desde, hasta, buscar), pagina, tamano, cancellationToken));

        /// <summary>Detalle del comprobante con sus ítems y su estado en SUNAT.</summary>
        [HttpGet("{idPublico:guid}")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await comprobantes.ObtenerAsync(idPublico, cancellationToken), Ok);

        /// <summary>Lista las notas de crédito y débito emitidas para este comprobante.</summary>
        [HttpGet("{idPublico:guid}/notas")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> ListarNotas(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await comprobantes.ListarNotasAsync(idPublico, cancellationToken), Ok);

        /// <summary>Vuelve a enviar a SUNAT un comprobante con error de envío. Responde 409 si ya fue aceptado o rechazado.</summary>
        [HttpPost("{idPublico:guid}/reenviar")]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Reenviar(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await comprobantes.ReenviarAsync(idPublico, cancellationToken), Ok);

        /// <summary>Solicita la anulación mediante comunicación de baja o resumen diario, según el tipo de comprobante.</summary>
        [HttpPost("{idPublico:guid}/anular")]
        [RequierePermiso(Permisos.ComprobantesAnular)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Anular(Guid idPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken) =>
            Responder(await lotes.AnularAsync(idPublico, solicitud, cancellationToken), resultado => Accepted(resultado));

        /// <summary>Descarga el XML firmado.</summary>
        [HttpGet("{idPublico:guid}/xml")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await comprobantes.DescargarXmlAsync(idPublico, cancellationToken), Archivo);

        /// <summary>Descarga la constancia de recepción de SUNAT (CDR), en ZIP.</summary>
        [HttpGet("{idPublico:guid}/cdr")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await comprobantes.DescargarCdrAsync(idPublico, cancellationToken), Archivo);

        /// <summary>Genera la representación impresa A4 o ticket de 80 mm.</summary>
        [HttpGet("{idPublico:guid}/pdf")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4,
            CancellationToken cancellationToken = default) =>
            Responder(await comprobantes.GenerarPdfAsync(idPublico, formato, cancellationToken), Archivo);

        private FileContentResult Archivo(ArchivoDescarga archivo) => File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
    }
}