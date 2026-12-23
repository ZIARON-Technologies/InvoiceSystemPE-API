using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta administrativa de vouchers de transferencia de la plataforma.</summary>
[Authorize]
[Route("api/plataforma/vouchers")]
[RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
public sealed class PlataformaVouchersController(IRevisionVouchersService revision) : ApiController
{
    /// <summary>Lista las transferencias pendientes de revisión.</summary>
    /// <param name="numeroPagina">Número de página, desde uno.</param>
    /// <param name="tamano">Cantidad de resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos mínimos para identificar las órdenes pendientes.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<Pagina<VoucherRevision>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar([FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await revision.ListarAsync(UsuarioActual, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el historial de transferencias aprobadas o rechazadas.</summary>
    /// <param name="cuentaId">Cuenta opcional para filtrar la consulta.</param>
    /// <param name="aprobado">Resultado opcional de la revisión.</param>
    /// <param name="numeroPagina">Número de página, desde uno.</param>
    /// <param name="tamano">Cantidad por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Decisiones sin datos bancarios ni ruta del archivo.</returns>
    [HttpGet("resueltos")]
    [ProducesResponseType<ApiResponse<Pagina<VoucherResueltoDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarResueltos([FromQuery] Guid? cuentaId, [FromQuery] bool? aprobado, [FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await revision.ListarResueltosAsync(UsuarioActual, cuentaId, aprobado, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga una evidencia pendiente tras verificar su huella; la acción queda auditada.</summary>
    /// <param name="idPublico">Identificador público del voucher.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>Archivo privado como descarga adjunta.</returns>
    [HttpGet("{idPublico:guid}/archivo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Descargar(Guid idPublico, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        var operationResponse = await revision.DescargarAsync(UsuarioActual, idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Contenido, operationResponse.Value.TipoContenido, operationResponse.Value.Nombre);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Aprueba o rechaza un voucher; la aprobación exige confirmar el abono bancario.</summary>
    /// <param name="idPublico">Identificador público del voucher.</param>
    /// <param name="solicitud">Decisión, motivo y datos verificados del abono cuando se aprueba.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la decisión; una aprobación aplica el primer período pagado en la misma transacción.</returns>
    [HttpPost("{idPublico:guid}/resolver")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolver(Guid idPublico, SolicitudResolucionVoucher solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await revision.ResolverAsync(UsuarioActual, idPublico, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}