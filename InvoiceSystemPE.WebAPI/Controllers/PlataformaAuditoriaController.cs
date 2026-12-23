using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Trazabilidad;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Trazabilidad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta de la auditoría y de los eventos técnicos de toda la plataforma. Exige el permiso de plataforma y haber
/// confirmado la identidad con verificación en dos pasos; cada consulta queda auditada. Solo lectura: no hay forma de
/// editar ni borrar registros desde la API.
/// </summary>
[Authorize]
[Route("api/plataforma")]
[RequierePermisoPlataforma(PermisosPlataforma.AuditoriaConsultar)]
public sealed class PlataformaAuditoriaController(IConsultaAuditoriaService consulta) : ApiController
{
    /// <summary>Lista la auditoría con filtros, de la más reciente a la más antigua.</summary>
    /// <param name="filtros">Cuenta, empresa, usuario, acción, resultado, rango (máximo 93 días), seguimiento y página.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de registros; <c>haySiguiente</c> indica si hay más.</returns>
    [HttpGet("auditoria")]
    [ProducesResponseType<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Auditoria([FromQuery] ConsultaAuditoria filtros, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await consulta.ListarPlataformaAsync(filtros, cancellationToken);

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
    /// <param name="filtros">Origen, tipo, rango (máximo 93 días), seguimiento y página.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de eventos.</returns>
    [HttpGet("eventos-tecnicos")]
    [ProducesResponseType<ApiResponse<PaginaConsulta<EventoTecnicoDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> EventosTecnicos([FromQuery] ConsultaEventosTecnicos filtros, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await consulta.ListarEventosAsync(filtros, cancellationToken);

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