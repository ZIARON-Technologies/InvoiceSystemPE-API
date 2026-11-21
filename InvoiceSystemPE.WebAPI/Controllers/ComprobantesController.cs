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
    /// <summary>
    /// Comprobantes electrónicos de la empresa activa: emitir, consultar, reenviar y descargar.
    /// </summary>
    [Authorize]
    [Route("api/comprobantes")]
    public class ComprobantesController(IComprobantesService comprobantes, ILotesSunatService lotes, IDescargasMasivasService descargas) : ApiController
    {
        /// <summary>
        /// Emite una factura, boleta o nota electrónica y la envía a SUNAT. Responde 201 con el comprobante y su estado: <c>Aceptado</c>,
        /// <c>AceptadoConObservaciones</c>, <c>Rechazado</c> o <c>ErrorEnvio</c> (si SUNAT no respondió, se reintenta
        /// solo). Con <c>claveIdempotencia</c> repetida devuelve el comprobante ya emitido.
        /// </summary>
        /// <param name="datos">Datos de la venta; el número lo asigna el sistema.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));
        }

        /// <summary>
        /// Lista paginada, del más reciente al más antiguo.
        /// </summary>
        /// <param name="tipoDocumento">01 factura, 03 boleta.</param>
        /// <param name="estado">Estado en SUNAT (Aceptado, Rechazado, ErrorEnvio…).</param>
        /// <param name="desde">Fecha de emisión desde (AAAA-MM-DD).</param>
        /// <param name="hasta">Fecha de emisión hasta (AAAA-MM-DD).</param>
        /// <param name="buscar">Serie-número (F001-25), documento o nombre del cliente.</param>
        /// <param name="pagina">Página, desde 1.</param>
        /// <param name="tamano">Comprobantes por página (máximo 100).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> Buscar([FromQuery] string tipoDocumento, [FromQuery] EstadoComprobante? estado,
            [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string buscar,
            [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
        {
            return Ok(await comprobantes.BuscarAsync(new FiltroLista(tipoDocumento, estado, desde, hasta, buscar), pagina, tamano, cancellationToken));
        }

        /// <summary>
        /// Facturas de anticipo del cliente (aceptadas, en la moneda indicada) que todavía se pueden descontar en una
        /// factura final.
        /// </summary>
        /// <param name="clienteNumeroDocumento">RUC del cliente.</param>
        /// <param name="moneda">Moneda de la factura final (PEN por defecto).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>Anticipos disponibles.</returns>
        [HttpGet("anticipos")]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        public async Task<IActionResult> ListarAnticipos([FromQuery] string clienteNumeroDocumento, [FromQuery] string moneda, CancellationToken cancellationToken)
        {
            return Ok(await comprobantes.ListarAnticiposAsync(clienteNumeroDocumento, moneda, cancellationToken));
        }

        /// <summary>
        /// Detalle del comprobante con sus ítems y su estado en SUNAT.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.ObtenerAsync(idPublico, cancellationToken), Ok);
        }

        /// <summary>
        /// Lista las notas de crédito y débito emitidas para este comprobante.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}/notas")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> ListarNotas(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.ListarNotasAsync(idPublico, cancellationToken), Ok);
        }

        /// <summary>
        /// Vuelve a enviar a SUNAT un comprobante con error de envío. Responde 409 si ya fue aceptado o rechazado.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost("{idPublico:guid}/reenviar")]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Reenviar(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.ReenviarAsync(idPublico, cancellationToken), Ok);
        }

        /// <summary>
        /// Solicita la anulación mediante comunicación de baja o resumen diario, según el tipo de comprobante.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="solicitud">Datos solicitados para la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost("{idPublico:guid}/anular")]
        [RequierePermiso(Permisos.ComprobantesAnular)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Anular(Guid idPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken)
        {
            return Responder(await lotes.AnularAsync(idPublico, solicitud, cancellationToken), resultado => Accepted(resultado));
        }

        /// <summary>
        /// Descarga el XML firmado.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}/xml")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.DescargarXmlAsync(idPublico, cancellationToken), Archivo);
        }

        /// <summary>
        /// Descarga la constancia de recepción de SUNAT (CDR), en ZIP.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}/cdr")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await comprobantes.DescargarCdrAsync(idPublico, cancellationToken), Archivo);
        }

        /// <summary>
        /// Genera la representación impresa A4 o ticket de 80 mm.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="formato">Valor de entrada 'formato'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}/pdf")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4,
            CancellationToken cancellationToken = default)
        {
            return Responder(await comprobantes.GenerarPdfAsync(idPublico, formato, cancellationToken), Archivo);
        }

        /// <summary>
        /// Envía al cliente el comprobante aceptado por SUNAT, con el PDF y el XML adjuntos. Si no se indica un correo,
        /// usa el del cliente del comprobante. 409 si el envío de correos aún no está configurado.
        /// </summary>
        /// <param name="idPublico">Comprobante.</param>
        /// <param name="solicitud">Correo de destino (opcional).</param>
        /// <param name="correoComprobantes">Servicio de envío.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>El correo al que se envió.</returns>
        [HttpPost("{idPublico:guid}/enviar-correo")]
        [RequierePermiso(Permisos.ComprobantesEmitir)]
        [EnableRateLimiting(Program.LimiteEmision)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> EnviarPorCorreo(Guid idPublico, SolicitudEnvioCorreo solicitud, [FromServices] ICorreoComprobantesService correoComprobantes, CancellationToken cancellationToken)
        {
            return Responder(await correoComprobantes.EnviarAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken), destino => Ok(new { destino }));
        }

        /// <summary>Crea un enlace temporal para compartir un comprobante aceptado por WhatsApp u otro canal.</summary>
        /// <param name="idPublico">Comprobante aceptado que se compartirá.</param>
        /// <param name="compartir">Servicio de enlaces compartibles.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>URL del comprobante, URL prellenada para WhatsApp y vencimiento.</returns>
        [HttpPost("{idPublico:guid}/enlaces-compartidos")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> CrearEnlaceCompartido(Guid idPublico, [FromServices] ICompartirComprobantesService compartir, CancellationToken cancellationToken)
        {
            return Responder(await compartir.CrearAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken), enlace => StatusCode(StatusCodes.Status201Created, enlace));
        }

        /// <summary>Revoca un enlace compartido para que deje de dar acceso público al comprobante.</summary>
        /// <param name="idPublico">Comprobante dueño del enlace.</param>
        /// <param name="enlaceId">Identificador del enlace a revocar.</param>
        /// <param name="compartir">Servicio de enlaces compartibles.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Confirmación de revocación.</returns>
        [HttpDelete("{idPublico:guid}/enlaces-compartidos/{enlaceId:long}")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> RevocarEnlaceCompartido(Guid idPublico, long enlaceId, [FromServices] ICompartirComprobantesService compartir, CancellationToken cancellationToken)
        {
            return Responder(await compartir.RevocarAsync(EmpresaActual, UsuarioActual, idPublico, enlaceId, cancellationToken), _ => NoContent());
        }

        /// <summary>Descarga en un ZIP los XML, CDR y PDF disponibles de un período.</summary>
        /// <param name="desde">Fecha inicial inclusiva.</param>
        /// <param name="hasta">Fecha final inclusiva.</param>
        /// <param name="cancellationToken">Cancela la generación del archivo.</param>
        /// <returns>Archivo ZIP de documentos de la empresa activa.</returns>
        [HttpGet("descargas-masivas")]
        [RequierePermiso(Permisos.ComprobantesVer)]
        public async Task<IActionResult> DescargarMasivo(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
        {
            return Responder(await descargas.DescargarAsync(desde, hasta, cancellationToken), Archivo);
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="archivo">Valor de entrada 'archivo'.</param>
        /// <returns>El resultado de la operación.</returns>
        private FileContentResult Archivo(ArchivoDescarga archivo)
        {
            return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
        }
    }
}