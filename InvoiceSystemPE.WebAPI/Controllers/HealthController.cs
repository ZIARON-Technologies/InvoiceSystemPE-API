using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Estado del servicio (monitoreo y despliegues). No requiere autenticación.</summary>
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                Status = "OK",
                TimestampUtc = DateTime.UtcNow
            });
        }
    }
}