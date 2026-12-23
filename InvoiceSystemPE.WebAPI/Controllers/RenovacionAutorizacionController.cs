using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Condiciones voluntarias de renovación; no ejecuta cobros.</summary>
[Authorize]
[Route("api/configuracion/plan/renovacion")]
public sealed class RenovacionAutorizacionController(RenovacionAutorizacionService renovacion, RenovacionProyeccionService proyeccion) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string SinAlmacenamiento = "no-store";

    /// <summary>Obtiene la versión y enlace de las condiciones que deben mostrarse antes de aceptar.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versión, enlace, texto, huella SHA-256 y disponibilidad de cobro automático.</returns>
    [HttpGet("condiciones")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CondicionesRenovacionPublicadas>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Condiciones(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await renovacion.CondicionesAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Simula la siguiente renovación y compara el importe con el límite aceptado.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cálculo informativo que no reserva ni ejecuta cobros.</returns>
    [HttpGet("proyeccion")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<ProyeccionRenovacion>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Proyectar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await proyeccion.ConsultarAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta la autorización vigente del propietario.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Condiciones registradas, si existen.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<AutorizacionRenovacionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await renovacion.ObtenerAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra condiciones aceptadas; no activa ni programa cobros automáticos.</summary>
    /// <param name="solicitud">Tarjeta y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Autorización registrada y disponibilidad de ejecución.</returns>
    [HttpPost]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<AutorizacionRenovacionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Autorizar(SolicitudAutorizacionRenovacion solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await renovacion.AutorizarAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Revoca la autorización para nuevos cobros.</summary>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la revocación y si existe un cargo iniciado pendiente.</returns>
    [HttpPost("revocar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<ResultadoRevocacionRenovacion>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revocar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await renovacion.RevocarAsync(EmpresaActual, UsuarioActual, cancellationToken);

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