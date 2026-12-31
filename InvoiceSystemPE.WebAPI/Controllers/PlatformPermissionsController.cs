using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administración de capacidades de plataforma, independientes de las empresas.</summary>
[Authorize]
[Route("api/platform/permissions")]
[RequiresPlatformPermission(PlatformPermissions.PermissionsManage)]
public sealed class PlatformPermissionsController(IPlatformPermissionService service) : ApiController
{
    /// <summary>Lista a las personas con permisos de plataforma vigentes.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Personas y permisos vigentes.</returns>
    [HttpGet("assignments")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PlatformPermissionUser>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAssigned(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await service.ListAssignedAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Busca a una persona por su correo exacto; el correo va en el cuerpo para no quedar en registros de URL.</summary>
    /// <param name="request">Correo de la persona.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Persona y permisos vigentes.</returns>
    [HttpPost("users/search")]
    [ProducesResponseType<ApiResponse<PlatformPermissionUser>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<PlatformPermissionUser>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Search(PlatformUserSearchRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await service.SearchAsync(CurrentUser, request, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Consulta los permisos vigentes de un usuario activo con MFA.</summary>
    /// <param name="userId">Identificador público del usuario.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Capacidades vigentes, sin datos de otras empresas.</returns>
    [HttpGet("users/{userId:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<string>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid userId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await service.ListAsync(userId, cancellationToken);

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
    /// <param name="userId">Identificador público del destinatario.</param>
    /// <param name="request">Permiso, estado, vencimiento opcional y motivo.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la modificación.</returns>
    [HttpPost("users/{userId:guid}")]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Change(Guid userId, PlatformPermissionRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await service.ChangeAsync(CurrentUser, userId, request, cancellationToken);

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