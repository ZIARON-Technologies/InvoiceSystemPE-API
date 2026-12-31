using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Centro de seguridad de la persona que inició sesión: estado de su protección y verificación en dos pasos (TOTP)
/// opcional, compatible con Microsoft Authenticator, Google Authenticator y cualquier aplicación RFC 6238.
/// No depende de una empresa activa.
/// </summary>
[Authorize]
[Route("api/my-profile/security")]
public class AccountSecurityController(IAccountSecurityService security, IAuthenticationService authentication) : ApiController
{
    /// <summary>
    /// Estado de la protección de la cuenta: correo confirmado, verificación en dos pasos, códigos de recuperación
    /// disponibles, celular y los canales con proveedor para verificarlo (vacío mientras no haya proveedor).
    /// </summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    [HttpGet]
    [ProducesResponseType<ApiResponse<SecurityStatus>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        var operationResponse = await security.GetStatusAsync(CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Empieza a activar la verificación en dos pasos: genera una clave nueva (guardada cifrada y pendiente de
    /// confirmar) y devuelve la URI <c>otpauth://</c>, el código QR ya dibujado (PNG en data URI, generado en el
    /// servidor) y la clave para escribirla a mano. Responde 409 si ya está activa.
    /// </summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/start")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<MfaSettings>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartMfa(CancellationToken cancellationToken)
    {
        var operationResponse = await security.StartSettingsAsync(CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Activa la verificación en dos pasos si el primer código de la aplicación es correcto. Devuelve los códigos
    /// de recuperación una sola vez: la API guarda solo su hash.
    /// </summary>
    /// <param name="request">Código de seis dígitos que muestra la aplicación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/confirm")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<GeneratedRecoveryCodes>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmMfa(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await security.ConfirmSettingsAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Genera códigos de recuperación nuevos (los anteriores dejan de servir). Pide un código vigente de la
    /// aplicación. Se muestran una sola vez.
    /// </summary>
    /// <param name="request">Código de seis dígitos que muestra la aplicación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/recovery-codes")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<GeneratedRecoveryCodes>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegenerateCodes(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await security.RegenerateCodesAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Desactiva la verificación en dos pasos. Exige la contraseña actual y un código de la aplicación (o un
    /// código de recuperación); borra la clave cifrada y los códigos de recuperación.
    /// </summary>
    /// <param name="request">Contraseña actual y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [HttpPost("mfa/deactivate")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateMfa(RequestDeactivateMfa request, CancellationToken cancellationToken)
    {
        var operationResponse = await security.DeactivateAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Envía un código al celular del perfil (mensaje de texto, llamada o WhatsApp, según los canales disponibles)
    /// para verificarlo. El celular verificado es solo un respaldo: nunca reemplaza a la aplicación autenticadora.
    /// </summary>
    /// <param name="request">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió.</returns>
    [HttpPost("phone/code")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<ResponseDestination>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendPhoneCode(PhoneCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await security.SendPhoneCodeAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica el celular con el código recibido.</summary>
    /// <param name="request">Código de 6 dígitos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si el celular quedó verificado.</returns>
    [HttpPost("phone/verify")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyPhone(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await security.VerifyPhoneAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Actividad reciente de la cuenta: inicios de sesión (marcando los de un equipo nuevo), intentos fallidos,
    /// bloqueos y cambios de seguridad, del más reciente al más antiguo.
    /// </summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Los últimos eventos.</returns>
    [HttpGet("activity")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SecurityEvent>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Activity(CancellationToken cancellationToken)
    {
        var operationResponse = await security.ActivityAsync(CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Vuelve a confirmar la contraseña (y el código, con verificación en dos pasos) antes de una acción crítica.
    /// Devuelve un token de acceso de la misma sesión y empresa que habilita esas acciones por unos minutos. Una
    /// contraseña o código incorrecto responde 400 por campo y suma al bloqueo progresivo; con la cuenta bloqueada,
    /// 423.
    /// </summary>
    /// <param name="request">Contraseña y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token nuevo y su vencimiento.</returns>
    [HttpPost("reauthenticate")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<ReauthenticatedToken>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Reauthenticate(ReauthenticationRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(SessionClaims.Session)?.Value, out var session))
        {
            var expired = ApiResponse<ReauthenticatedToken>.AuthenticationFailure(AuthenticationErrorKind.InvalidSession);
            return StatusCode(expired.HttpStatusCode, expired);
        }

        var company = Guid.TryParse(User.FindFirst(SessionClaims.Company)?.Value, out var companyId) ? companyId : (Guid?)null;
        var result = await authentication.ReauthenticateAsync(CurrentUser, session, company, request, cancellationToken);
        if (result.Status)
        {
            return Ok(result);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }
}