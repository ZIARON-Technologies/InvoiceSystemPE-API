using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Estado y consumos del plan de la empresa activa.</summary>
[Authorize]
[Route("api/configuracion/plan")]
public sealed class SuscripcionController(ISuscripcionesService suscripciones) : ApiController
{
    /// <summary>Devuelve plan vigente, límites y consumos del mes de la cuenta.</summary>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken) => Responder(await suscripciones.ObtenerAsync(EmpresaActual, cancellationToken), Ok);
}