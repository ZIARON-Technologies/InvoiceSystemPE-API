using System.Reflection;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Estado del servicio (monitoreo y despliegues). No requiere autenticación.</summary>
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly IHostEnvironment _environment;

        public HealthController(IHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Get()
        {
            var version = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

            return Ok(new
            {
                Status = "OK",
                Service = "InvoiceSystemPE.WebAPI",
                Version = version,
                Environment = _environment.EnvironmentName,
                TimestampUtc = DateTime.UtcNow
            });
        }
    }
}