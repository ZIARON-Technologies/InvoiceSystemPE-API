using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta administrativa de solicitudes comerciales.</summary>
[Authorize]
[Route("api/plataforma/planes-personalizados/solicitudes")]
public sealed class PlataformaSolicitudesPlanPersonalizadoController(SolicitudesPlanPersonalizadoPlataformaService solicitudes, PropuestasPersonalizadasService propuestas) : ApiController
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas, conservando un motivo visible para su titular.</summary>
    /// <param name="solicitudId">Identificador público de la solicitud.</param>
    /// <param name="entrada">Motivo del cierre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado del cierre.</returns>
    [HttpPost("{solicitudId:guid}/cerrar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cerrar(Guid solicitudId, SolicitudCierrePlanPersonalizado entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await solicitudes.CerrarAsync(UsuarioActual, solicitudId, entrada?.Motivo, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Publica una versión inmutable de la propuesta de una solicitud.</summary>
    /// <param name="solicitudId">Identificador público de la solicitud.</param>
    /// <param name="entrada">Condiciones y vencimiento de la propuesta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Propuesta publicada sin contratación ni cobro.</returns>
    [HttpPost("{solicitudId:guid}/propuesta")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<PropuestaPersonalizadaDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Proponer(Guid solicitudId, PropuestaPersonalizadaEntrada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await propuestas.ProponerAsync(UsuarioActual, solicitudId, entrada, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista solicitudes de cuentas para operadores autorizados de plataforma.</summary>
    /// <param name="antesDe">Cursor anterior; cero para la primera página.</param>
    /// <param name="limite">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Solicitudes comerciales e identificadores públicos de cuenta.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(long antesDe = 0, int limite = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await solicitudes.ListarAsync(UsuarioActual, antesDe, limite, cancellationToken);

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