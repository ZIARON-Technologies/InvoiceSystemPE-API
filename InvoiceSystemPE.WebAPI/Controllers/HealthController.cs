using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Monitoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado del servicio (monitoreo y despliegues). No requiere autenticación: <c>/api/health</c> indica que la aplicación
/// responde y <c>/api/health/ready</c>, que además sus dependencias responden.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController(IHealthService service) : ControllerBase
{
    /// <summary>
    /// Indica si la API está disponible y devuelve su versión y la hora UTC del servidor.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<HealthStatus>>(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var response = service.Get();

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
    /// Indica si la API puede atender solicitudes: comprueba que sus dependencias (como la base de datos) respondan.
    /// Responde 503 si alguna no responde, para que el despliegue no le envíe tráfico.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("ready")]
    [ProducesResponseType<ApiResponse<ReadinessStatus>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<ReadinessStatus>>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetReady(CancellationToken cancellationToken)
    {
        var response = await service.GetPreparationAsync(cancellationToken);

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