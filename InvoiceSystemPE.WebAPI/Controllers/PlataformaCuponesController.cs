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
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(await cupones.ListarAsync(cancellationToken));
    }

    /// <summary>Crea un cupón sin aplicarlo ni modificar suscripciones.</summary>
    /// <param name="solicitud">Condiciones y destinatarios opcionales.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Regla promocional registrada.</returns>
    [HttpPost]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Crear(SolicitudCuponPromocional solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return Responder(await cupones.CrearAsync(UsuarioActual, solicitud, cancellationToken), Ok);
    }

    /// <summary>Desactiva un cupón conservando su historial.</summary>
    /// <param name="idPublico">Identificador del cupón.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{idPublico:guid}/desactivar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Desactivar(Guid idPublico, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return Responder(await cupones.DesactivarAsync(UsuarioActual, idPublico, cancellationToken), resultado => Ok(resultado));
    }
}