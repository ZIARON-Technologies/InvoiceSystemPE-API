using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Permisos de plataforma vigentes del propio usuario, para que el frontend muestre u oculte el área de plataforma. No
/// autoriza nada: cada endpoint de plataforma vuelve a comprobar el permiso y exige confirmar la identidad con MFA.
/// </summary>
[Authorize]
[Route("api/plataforma/mis-permisos")]
public sealed class PlataformaAccesoController(IPermisosPlataformaService servicio) : ApiController
{
    /// <summary>Lista los códigos de permiso de plataforma vigentes del usuario de la sesión (vacía si no tiene).</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Códigos de permiso.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<string>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var usuario = User.UsuarioIdPublico();
        var response = await servicio.ListarPropiosAsync(usuario, cancellationToken);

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