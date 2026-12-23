using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administración de capacidades de plataforma, independientes de las empresas.</summary>
[Authorize]
[Route("api/plataforma/permisos")]
[RequierePermisoPlataforma(PermisosPlataforma.PermisosAdministrar)]
public sealed class PlataformaPermisosController(IPermisosPlataformaService servicio) : ApiController
{
    /// <summary>Consulta los permisos vigentes de un usuario activo con MFA.</summary>
    /// <param name="usuarioId">Identificador público del usuario.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Capacidades vigentes, sin datos de otras empresas.</returns>
    [HttpGet("usuarios/{usuarioId:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<string>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(Guid usuarioId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await servicio.ListarAsync(usuarioId, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Concede o revoca una capacidad permitida a otra persona y registra la acción.</summary>
    /// <param name="usuarioId">Identificador público del destinatario.</param>
    /// <param name="solicitud">Permiso, estado, vencimiento opcional y motivo.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la modificación.</returns>
    [HttpPost("usuarios/{usuarioId:guid}")]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cambiar(Guid usuarioId, SolicitudPermisoPlataforma solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await servicio.CambiarAsync(UsuarioActual, usuarioId, solicitud, cancellationToken);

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