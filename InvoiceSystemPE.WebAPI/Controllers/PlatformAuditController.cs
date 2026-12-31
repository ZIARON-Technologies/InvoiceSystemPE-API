using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Traceability;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Traceability;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta de la auditoría y de los eventos técnicos de toda la plataforma. Exige el permiso de plataforma y haber
/// confirmado la identidad con verificación en dos pasos; cada consulta queda auditada. Solo lectura: no hay forma de
/// editar ni borrar registros desde la API.
/// </summary>
[Authorize]
[Route("api/platform")]
[RequiresPlatformPermission(PlatformPermissions.AuditQuery)]
public sealed class PlatformAuditController(IAuditQueryService query) : ApiController
{
    /// <summary>Lista la auditoría con filtros, de la más reciente a la más antigua.</summary>
    /// <param name="filters">Cuenta, empresa, usuario, acción, resultado, rango (máximo 93 días), seguimiento y página.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de registros; <c>haySiguiente</c> indica si hay más.</returns>
    [HttpGet("audit")]
    [ProducesResponseType<ApiResponse<PageQuery<AuditLogEntry>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Audit([FromQuery] AuditQuery filters, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await query.ListPlatformAsync(filters, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista los eventos técnicos (errores, tiempos agotados, solicitudes lentas, fallos del Worker y del navegador).</summary>
    /// <param name="filters">Origen, tipo, rango (máximo 93 días), seguimiento y página.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de eventos.</returns>
    [HttpGet("technical-events")]
    [ProducesResponseType<ApiResponse<PageQuery<TechnicalEventDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> TechnicalEvents([FromQuery] TechnicalEventQuery filters, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await query.ListEventsAsync(filters, cancellationToken);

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