using InvoiceSystemPE.Application.Monitoreo;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado del servicio (monitoreo y despliegues). No requiere autenticación.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController(EstadoServicioService servicio) : ControllerBase
{
    /// <summary>
    /// Indica si la API está disponible y devuelve la hora UTC del servidor.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<EstadoServicio>>(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var response = servicio.Obtener();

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