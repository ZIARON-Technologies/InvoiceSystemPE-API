using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administra los destinos bancarios de la plataforma.</summary>
[Authorize]
[Route("api/plataforma/destinos-transferencia")]
public sealed class PlataformaDestinosTransferenciaController(DestinosTransferenciaService destinos) : ApiController
{
    /// <summary>Lista destinos activos e históricos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Destinos registrados.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<DestinoTransferenciaDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var operationResponse = await destinos.ListarAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea un destino bancario; no confirma pagos.</summary>
    /// <param name="solicitud">Datos del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Destino creado.</returns>
    [HttpPost]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<DestinoTransferenciaDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(SolicitudDestinoTransferencia solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await destinos.CrearAsync(UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Desactiva un destino sin borrar el historial.</summary>
    /// <param name="destinoId">Identificador público del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{destinoId:guid}/desactivar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Desactivar(Guid destinoId, CancellationToken cancellationToken)
    {
        var operationResponse = await destinos.DesactivarAsync(UsuarioActual, destinoId, cancellationToken);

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