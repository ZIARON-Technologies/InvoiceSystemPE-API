using InvoiceSystemPE.Domain.Interfaces;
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
public sealed class PlataformaAccesoController(IRepositorioPermisosPlataforma permisos, TimeProvider reloj) : ApiController
{
    /// <summary>Lista los códigos de permiso de plataforma vigentes del usuario de la sesión (vacía si no tiene).</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Códigos de permiso.</returns>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var usuario = User.UsuarioIdPublico();
        IReadOnlyList<string> codigos = usuario is null ? [] : await permisos.ListarVigentesAsync(usuario.Value, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return Ok(codigos);
    }
}