using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Comprobantes electrónicos de la empresa activa: emitir, consultar, reenviar y descargar.
/// </summary>
[Authorize]
[Route("api/comprobantes")]
public class ComprobantesController(IComprobantesService comprobantes, ILotesSunatService lotes, IDescargasMasivasService descargas, IAtajosEmisionService atajos) : ApiController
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
    [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.NotasEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<ComprobanteDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken)
    {
        // Facturas y boletas, notas y notas que anulan una venta piden permisos distintos.
        if (!PermisosEmision.Requeridos(datos).All(User.TienePermiso))
        {
            return RequierePermisoAttribute.Prohibido(AppResponseMessages.AccessMessages.Message006, AppResponseCodes.Messages.AccessMessages.Message006);
        }

        var operationResponse = await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filtros">Filtros de tipo, estado, fechas, búsqueda y paginación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Comprobantes que coinciden con los filtros.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<Pagina<ComprobanteResumen>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Buscar([FromQuery] ComprobantesConsulta filtros, CancellationToken cancellationToken = default)
    {
        var response = await comprobantes.BuscarAsync(new FiltroLista(filtros.TipoDocumento, filtros.Estado, filtros.Desde, filtros.Hasta, filtros.Buscar) { Situacion = filtros.Situacion }, filtros.Pagina, filtros.Tamano, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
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
    [ProducesResponseType<ApiResponse<IReadOnlyList<AnticipoDisponible>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarAnticipos([FromQuery] string clienteNumeroDocumento, [FromQuery] string moneda, CancellationToken cancellationToken)
    {
        var response = await comprobantes.ListarAnticiposAsync(clienteNumeroDocumento, moneda, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Ítems de la última factura o boleta emitida al cliente, para repetir la venta. Sin ventas previas, el valor es nulo.
    /// </summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Última venta al cliente.</returns>
    [HttpGet("ultima-venta")]
    [RequierePermiso(Permisos.ComprobantesEmitir)]
    [ProducesResponseType<ApiResponse<UltimaVentaCliente>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UltimaVenta([FromQuery] string clienteNumeroDocumento, CancellationToken cancellationToken)
    {
        var response = await atajos.UltimaVentaAsync(clienteNumeroDocumento, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Ítems que la empresa vendió con más frecuencia en los últimos 90 días, con el precio de su última venta.
    /// </summary>
    /// <param name="moneda">Moneda de la venta (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Ítems frecuentes.</returns>
    [HttpGet("items-frecuentes")]
    [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.NotasEmitir)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ItemFrecuente>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ItemsFrecuentes([FromQuery] string moneda, CancellationToken cancellationToken)
    {
        var response = await atajos.FrecuentesAsync(moneda, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Detalle del comprobante con sus ítems y su estado en SUNAT.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<ComprobanteDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await comprobantes.ObtenerAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Lista las notas de crédito y débito emitidas para este comprobante.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}/notas")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<NotaResumen>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarNotas(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await comprobantes.ListarNotasAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante con error de envío. Responde 409 si ya fue aceptado o rechazado.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("{idPublico:guid}/reenviar")]
    [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.NotasEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<ComprobanteDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reenviar(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await comprobantes.ReenviarAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
    [ProducesResponseType<ApiResponse<LoteCreado>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Anular(Guid idPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await lotes.AnularAsync(idPublico, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Accepted(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Descarga el XML firmado.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarXml(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await comprobantes.DescargarXmlAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Descarga la constancia de recepción de SUNAT (CDR), en ZIP.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarCdr(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await comprobantes.DescargarCdrAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Genera la representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> GenerarPdf(Guid idPublico, [FromQuery] FormatoPdfComprobante formato = FormatoPdfComprobante.A4,
        CancellationToken cancellationToken = default)
    {
        var operationResponse = await comprobantes.GenerarPdfAsync(idPublico, formato, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
    [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.NotasEmitir)]
    [EnableRateLimiting(Program.LimiteEmision)]
    [ProducesResponseType<ApiResponse<DestinoRespuesta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EnviarPorCorreo(Guid idPublico, SolicitudEnvioCorreo solicitud, [FromServices] ICorreoComprobantesService correoComprobantes, CancellationToken cancellationToken)
    {
        var operationResponse = await correoComprobantes.EnviarAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea un enlace temporal para compartir un comprobante aceptado por WhatsApp u otro canal.</summary>
    /// <param name="idPublico">Comprobante aceptado que se compartirá.</param>
    /// <param name="compartir">Servicio de enlaces compartibles.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>URL del comprobante, URL prellenada para WhatsApp y vencimiento.</returns>
    [HttpPost("{idPublico:guid}/enlaces-compartidos")]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<EnlaceCompartidoComprobante>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearEnlaceCompartido(Guid idPublico, [FromServices] ICompartirComprobantesService compartir, CancellationToken cancellationToken)
    {
        var operationResponse = await compartir.CrearAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
        var operationResponse = await compartir.RevocarAsync(EmpresaActual, UsuarioActual, idPublico, enlaceId, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga en un ZIP los XML, CDR y PDF disponibles de un período.</summary>
    /// <param name="desde">Fecha inicial inclusiva.</param>
    /// <param name="hasta">Fecha final inclusiva.</param>
    /// <param name="cancellationToken">Cancela la generación del archivo.</param>
    /// <returns>Archivo ZIP de documentos de la empresa activa.</returns>
    [HttpGet("descargas-masivas")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequierePermiso(Permisos.ComprobantesVer)]
    public async Task<IActionResult> DescargarMasivo(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        var operationResponse = await descargas.DescargarAsync(EmpresaActual, desde, hasta, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}