using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Traceability;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Recepción de errores del navegador. Es público (un error puede ocurrir antes de iniciar sesión), pero solo acepta
/// llamadas del propio frontend, con cuota por IP y cuerpo pequeño. El usuario y la empresa salen del token si lo hay;
/// nunca del cuerpo. El texto se depura (tokens, correos y números largos) antes de guardarlo.
/// </summary>
[Route("api/telemetry")]
public sealed class TelemetryController(IClientErrorService errors) : ApiController
{
    /// <summary>Tamaño máximo del reporte, en bytes.</summary>
    public const int MaxBytes = 16 * 1024;

    /// <summary>Registra un error del navegador. Responde 202 aunque el error se descarte por carga.</summary>
    /// <param name="error">Tipo, mensaje, pantalla, pila, versión y seguimiento.</param>
    /// <returns>202 si se aceptó; 400 si faltan datos.</returns>
    [HttpPost("client-errors")]
    [AllowAnonymous]
    [TrustedOrigin]
    [EnableRateLimiting(Program.CustomerErrorLimit)]
    [RequestSizeLimit(MaxBytes)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public IActionResult RegisterError(ClientError error)
    {
        var company = Guid.TryParse(User.FindFirst(Infrastructure.Security.SessionClaims.Company)?.Value, out var id) ? id : (Guid?)null;
        var operationResponse = errors.Receive(error, User.UserPublicId(), company);

        if (operationResponse.Status)
        {
            return Accepted(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}