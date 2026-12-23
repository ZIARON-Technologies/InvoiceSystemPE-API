using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Configuración de reglas promocionales de la plataforma.</summary>
[Authorize]
[Route("api/plataforma/cupones")]
public sealed class PlataformaCuponesController(ICuponesService cupones) : ApiController
{
    /// <summary>Lista cupones configurados; no indica redenciones.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Reglas promocionales de la plataforma.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CuponPromocionalDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await cupones.ListarAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Crea un cupón sin aplicarlo ni modificar suscripciones.</summary>
    /// <param name="solicitud">Condiciones y destinatarios opcionales.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Regla promocional registrada.</returns>
    [HttpPost]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<CuponPromocionalDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Crear(SolicitudCuponPromocional solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await cupones.CrearAsync(UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Desactiva un cupón conservando su historial.</summary>
    /// <param name="idPublico">Identificador del cupón.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{idPublico:guid}/desactivar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Desactivar(Guid idPublico, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await cupones.DesactivarAsync(UsuarioActual, idPublico, cancellationToken);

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