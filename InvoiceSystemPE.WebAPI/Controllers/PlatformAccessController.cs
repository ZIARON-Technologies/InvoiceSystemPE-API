using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Permisos de plataforma vigentes del propio usuario, para que el frontend muestre u oculte el área de plataforma. No
/// autoriza nada: cada endpoint de plataforma vuelve a comprobar el permiso y exige confirmar la identidad con MFA.
/// </summary>
[Authorize]
[Route("api/platform/my-permissions")]
public sealed class PlatformAccessController(IPlatformPermissionService service) : ApiController
{
    /// <summary>Lista los códigos de permiso de plataforma vigentes del usuario de la sesión (vacía si no tiene).</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Códigos de permiso.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<string>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var user = User.UserPublicId();
        var response = await service.ListOwnAsync(user, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}