using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Monitoreo;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado de los servicios externos (SUNAT, pasarelas de pago, correo y consulta de documentos). Es informativo: a
/// diferencia de <c>/api/health/ready</c>, no decide el tráfico. Solo para el personal de plataforma, porque revela qué
/// proveedores usa el sistema.
/// </summary>
[Authorize]
[Route("api/health/external")]
[RequierePermisoPlataforma(PermisosPlataforma.AuditoriaConsultar)]
public sealed class ExternalHealthController(IEstadoServicioService servicio) : ApiController
{
    /// <summary>
    /// Indica si responde cada servicio externo y en cuánto tiempo. La comprobación se reutiliza durante un minuto.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<ServiciosExternosVerificados>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await servicio.ObtenerServiciosExternosAsync(cancellationToken);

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