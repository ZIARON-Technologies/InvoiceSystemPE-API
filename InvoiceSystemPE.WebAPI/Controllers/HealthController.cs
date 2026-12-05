using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado del servicio (monitoreo y despliegues). No requiere autenticación.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Indica si la API está disponible y devuelve la hora UTC del servidor.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<InvoiceSystemPE.WebAPI.Respuestas.ApiResponse<object>>(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "OK",
            TimestampUtc = DateTime.UtcNow
        });
    }
}