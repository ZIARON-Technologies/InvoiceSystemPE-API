using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Perfiles y usuarios de la empresa activa. Cada acción exige el permiso "seguridad.administrar".
/// </summary>
[Authorize]
[Route("api/security")]
[RequiresPermission(Permissions.SecurityManage)]
public class SecurityController(ISecurityService security) : ApiController
{
    /// <summary>
    /// Permisos del sistema agrupados por módulo (para armar perfiles).
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("permissions")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PermissionGroupOption>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPermissionsAsync(CancellationToken cancellationToken)
    {
        var response = await security.ListPermissionsAsync(cancellationToken);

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
    /// Lista los perfiles de acceso de la empresa activa.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("roles")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RoleDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListRoles(CancellationToken cancellationToken)
    {
        var operationResponse = await security.RolesAsync(CurrentCompany, cancellationToken);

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
    /// Crea un perfil de acceso con los permisos indicados.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("roles")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<RoleDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRole(AccessRoleData data, CancellationToken cancellationToken)
    {
        var operationResponse = await security.CreateRoleAsync(CurrentCompany, CurrentUser, data, cancellationToken);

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
    /// Actualiza el nombre, descripción y permisos de un perfil.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("roles/{publicId:guid}")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<RoleDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRole(Guid publicId, AccessRoleData data, CancellationToken cancellationToken)
    {
        var operationResponse = await security.UpdateRoleAsync(CurrentCompany, CurrentUser, publicId, data, cancellationToken);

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
    /// Elimina un perfil que no sea predefinido ni esté asignado a usuarios.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpDelete("roles/{publicId:guid}")]
    [RequiresReauthentication]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteRole(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await security.DeleteRoleAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Lista las personas que tienen acceso a la empresa activa.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("users")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CompanyUserSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListUsers(CancellationToken cancellationToken)
    {
        var operationResponse = await security.UsersAsync(CurrentCompany, CurrentUser, cancellationToken);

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
    /// Da acceso a una persona por su correo. Si aún no tiene cuenta, se crea con una contraseña temporal que
    /// viene en la respuesta una sola vez.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("users")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<AddedUser>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddUser(NewAccessData data, CancellationToken cancellationToken)
    {
        var operationResponse = await security.AddUserAsync(CurrentCompany, CurrentUser, data, cancellationToken);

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
    /// Cambia el perfil o estado de acceso de una persona en la empresa.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("users/{publicId:guid}")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<CompanyUserSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAccess(Guid publicId, AccessData data, CancellationToken cancellationToken)
    {
        var operationResponse = await security.UpdateAccessAsync(CurrentCompany, CurrentUser, publicId, data, cancellationToken);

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
    /// Quita el acceso de una persona a la empresa activa sin eliminar su cuenta (baja lógica): deja de ver la
    /// empresa en su selector, panel y reportes en menos de un minuto, y se conserva el historial. Volver a darle
    /// acceso reactiva el mismo registro.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpDelete("users/{publicId:guid}")]
    [RequiresReauthentication]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveAccess(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await security.RemoveAccessAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Restablece el acceso de una persona (perdió su contraseña temporal, su contraseña o su teléfono): genera una
    /// contraseña temporal nueva que se muestra una sola vez, desactiva su verificación en dos pasos y cierra sus
    /// sesiones. Solo para personas cuya cuenta administra esta cuenta; nunca la propia.
    /// </summary>
    /// <param name="publicId">Persona a restablecer.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal nueva.</returns>
    [HttpPost("users/{publicId:guid}/reset-access")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<ResetAccess>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ResetAccess(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await security.ResetAccessAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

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