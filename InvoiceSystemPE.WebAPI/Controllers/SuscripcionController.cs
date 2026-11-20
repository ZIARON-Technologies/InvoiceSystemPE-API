using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado y consumos del plan de la empresa activa.
/// </summary>
[Authorize]
[Route("api/configuracion/plan")]
public sealed class SuscripcionController(ISuscripcionesService suscripciones) : ApiController
{
    /// <summary>Lista los planes vigentes, sus precios mensuales, límites y beneficios.</summary>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Catálogo comercial de planes activos.</returns>
    [HttpGet("catalogo")]
    [AllowAnonymous]
    public async Task<IActionResult> ListarPlanes(CancellationToken cancellationToken)
    {
        return Ok(await suscripciones.ListarPlanesAsync(cancellationToken));
    }
    /// <summary>
    /// Devuelve plan vigente, límites y consumos del mes de la cuenta.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        return Responder(await suscripciones.ObtenerAsync(EmpresaActual, cancellationToken), Ok);
    }
}