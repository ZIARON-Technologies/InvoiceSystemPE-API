using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.MyProfile;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Registro, inicio y cierre de sesión. El token de acceso va en la respuesta (el frontend lo guarda solo en
/// memoria); el de refresco, en una cookie HttpOnly.
/// </summary>
[Route("api/auth")]
[TrustedOrigin]
public class AuthController(IAuthenticationService authentication, IMyProfileService myProfile) : ApiController
{

    /// <summary>
    /// Datos del formulario de registro.
    /// </summary>
    /// <param name="Names">Nombres.</param>
    /// <param name="PaternalSurname">Apellido paterno.</param>
    /// <param name="MaternalSurname">Apellido materno.</param>
    /// <param name="Email">Correo electrónico.</param>
    /// <param name="Password">Contraseña.</param>
    public sealed record SignUpRequest(string Names, string PaternalSurname, string MaternalSurname, string Email, string Password);

    /// <summary>
    /// Correo y contraseña para iniciar sesión.
    /// </summary>
    /// <param name="Email">Correo electrónico.</param>
    /// <param name="Password">Contraseña.</param>
    public sealed record SignInRequest(string Email, string Password);

    /// <summary>
    /// Empresa a la que se cambia la sesión.
    /// </summary>
    /// <param name="PublicId">Identificador público.</param>
    public sealed record ChangeCompanyRequest([property: System.Text.Json.Serialization.JsonRequired] Guid PublicId);

    /// <summary>
    /// Correo de la cuenta que quiere recuperar su contraseña.
    /// </summary>
    /// <param name="Email">Correo electrónico.</param>
    public sealed record RecoverPasswordRequest(string Email);

    /// <summary>
    /// Correo al que se reenvía la confirmación.
    /// </summary>
    /// <param name="Email">Correo electrónico.</param>
    public sealed record ResendConfirmationRequest(string Email);

    /// <summary>
    /// Token del enlace de confirmación.
    /// </summary>
    /// <param name="Token">Token recibido por correo.</param>
    public sealed record ConfirmEmailRequest(string Token);

    /// <summary>
    /// Token del enlace de recuperación y contraseña nueva.
    /// </summary>
    /// <param name="Token">Token recibido por correo.</param>
    /// <param name="NewPassword">Contraseña nueva.</param>
    public sealed record ResetPasswordRequest(string Token, string NewPassword);

    /// <summary>Segundo paso del inicio de sesión con verificación en dos pasos.</summary>
    /// <param name="Challenge">Desafío recibido en la respuesta de <c>iniciar-sesion</c>.</param>
    /// <param name="Code">Seis dígitos de la aplicación autenticadora o un código de recuperación (<c>ABCDE-FGHJK</c>).</param>
    public sealed record SecondFactorRequest([property: System.Text.Json.Serialization.JsonRequired] Guid Challenge, string Code);

    /// <summary>Pedido de un código de recuperación por correo.</summary>
    /// <param name="Email">Correo de la cuenta.</param>
    public sealed record RecoveryCodeRequest(string Email);

    /// <summary>Restablecer la contraseña con el código recibido por correo.</summary>
    /// <param name="Email">Correo de la cuenta.</param>
    /// <param name="Code">Código de seis dígitos recibido por correo.</param>
    /// <param name="NewPassword">Contraseña nueva.</param>
    public sealed record ResetWithCodeRequest(string Email, string Code, string NewPassword);

    /// <summary>Pide un código de respaldo al celular verificado durante el segundo paso.</summary>
    /// <param name="Challenge">Desafío recibido al validar la contraseña.</param>
    /// <param name="Channel">Mensaje de texto, llamada o WhatsApp.</param>
    public sealed record ChallengePhoneCodeRequest([property: System.Text.Json.Serialization.JsonRequired] Guid Challenge, [property: System.Text.Json.Serialization.JsonRequired] VerificationChannel Channel);

    /// <summary>Confirma el correo con el código de 6 dígitos.</summary>
    /// <param name="Email">Correo de la cuenta.</param>
    /// <param name="Code">Código recibido.</param>
    public sealed record ConfirmEmailWithCodeRequest(string Email, string Code);

    /// <summary>
    /// Crea la cuenta y su período de prueba. No inicia sesión ni entrega tokens: la persona debe entrar
    /// expresamente con sus credenciales.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("sign-up")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(SignUpRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.RegisterAsync(new SignUpCommand(request.Names ?? "", request.PaternalSurname ?? "", request.MaternalSurname ?? "", request.Email ?? "", request.Password ?? ""), cancellationToken);

        if (result.Status)
        {
            return StatusCode(StatusCodes.Status201Created, result);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Inicia sesión. Cierra las sesiones abiertas en otros navegadores (sesión única). Con una sola empresa entra
    /// con ella; con varias, la sesión empieza sin empresa hasta que el usuario elija.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("sign-in")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<SessionData>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<SecondFactorChallengeData>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> SignIn(SignInRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.PublicSignInAsync(new SignInCommand(request.Email ?? "", request.Password ?? ""), Customer(), cancellationToken);

        if (result.Status)
        {
            if (result.Value is SessionData session)
            {
                RefreshCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpires);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
        else
        {
            if (result.AuthenticationError is AuthenticationErrorKind.InvalidSession or AuthenticationErrorKind.ReplacedSession or AuthenticationErrorKind.InactiveAccount)
            {
                RefreshCookie.Delete(Response);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Segundo paso del inicio de sesión cuando la cuenta tiene verificación en dos pasos. Recibe el desafío que
    /// entregó <c>iniciar-sesion</c> (respuesta 202) y el código de la aplicación autenticadora o un código de
    /// recuperación; si es correcto, abre la sesión igual que un inicio normal. Cada código incorrecto resta un
    /// intento del desafío y suma al bloqueo progresivo de la cuenta (423).
    /// </summary>
    /// <param name="request">Desafío y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La sesión abierta o el motivo del rechazo.</returns>
    [AllowAnonymous]
    [HttpPost("second-factor")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<SessionData>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> SecondFactor(SecondFactorRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.VerifyPublicSecondFactorAsync(new SecondFactorCommand(request.Challenge, request.Code ?? ""), Customer(), cancellationToken);

        if (result.Status)
        {
            if (result.Value is SessionData session)
            {
                RefreshCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpires);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
        else
        {
            if (result.AuthenticationError is AuthenticationErrorKind.InvalidSession or AuthenticationErrorKind.ReplacedSession or AuthenticationErrorKind.InactiveAccount)
            {
                RefreshCookie.Delete(Response);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Renueva la sesión con la cookie (al recargar la página o cuando vence el token de acceso).
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("renew")]
    [ProducesResponseType<ApiResponse<SessionData>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Renew(CancellationToken cancellationToken)
    {
        var result = await authentication.RenewPublicAsync(RefreshCookie.Read(Request), Customer(), cancellationToken);

        if (result.Status)
        {
            if (result.Value is SessionData session)
            {
                RefreshCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpires);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
        else
        {
            if (result.AuthenticationError is AuthenticationErrorKind.InvalidSession or AuthenticationErrorKind.ReplacedSession or AuthenticationErrorKind.InactiveAccount)
            {
                RefreshCookie.Delete(Response);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Cierra la sesión actual y elimina la cookie de refresco.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("sign-out")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SignOut(CancellationToken cancellationToken)
    {
        await authentication.SignOutAsync(RefreshCookie.Read(Request), cancellationToken);
        RefreshCookie.Delete(Response);

        return NoContent();
    }

    /// <summary>
    /// Pasa la sesión a otra empresa del usuario.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [Authorize]
    [HttpPost("company")]
    [ProducesResponseType<ApiResponse<SessionData>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangeCompany(ChangeCompanyRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.ChangePublicCompanyAsync(RefreshCookie.Read(Request), request.PublicId, Customer(), cancellationToken);

        if (result.Status)
        {
            if (result.Value is SessionData session)
            {
                RefreshCookie.Write(Response, session.RefreshToken, session.RefreshTokenExpires);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
        else
        {
            if (result.AuthenticationError is AuthenticationErrorKind.InvalidSession or AuthenticationErrorKind.ReplacedSession or AuthenticationErrorKind.InactiveAccount)
            {
                RefreshCookie.Delete(Response);
            }

            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Cambia la contraseña del usuario de la sesión y cierra las sesiones de otros navegadores (la de este se
    /// mantiene: por eso va bajo /api/auth, donde viaja la cookie). Tras cambiar una contraseña temporal, el
    /// frontend llama a /renovar para recibir un token completo.
    /// </summary>
    /// <param name="change">Valor de entrada 'change'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [Authorize]
    [HttpPost("change-password")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(PasswordChange change, CancellationToken cancellationToken)
    {
        var operationResponse = await myProfile.ChangePasswordAsync(CurrentUser, change, RefreshCookie.Read(Request), cancellationToken);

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
    /// Pide el enlace para crear una contraseña nueva. Responde igual exista o no el correo.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [AllowAnonymous]
    [HttpPost("recover-password")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecoverPassword(RecoverPasswordRequest request, CancellationToken cancellationToken)
    {
        var response = await authentication.RequestRecoveryAsync(request.Email, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Indica si el envío de correos está activo (recuperar contraseña, confirmar correo e invitaciones). Es un dato
    /// general del sistema, igual para cualquier visitante: no revela si un correo tiene cuenta.
    /// </summary>
    /// <returns><c>true</c> si hay proveedor de correo configurado.</returns>
    [AllowAnonymous]
    [HttpGet("active-email")]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public IActionResult ActiveEmail()
    {
        return Ok(ApiResponse<bool>.Ok(authentication.ActiveEmail));
    }

    /// <summary>
    /// Envía por correo un código de seis dígitos para restablecer la contraseña (alternativa al enlace). Siempre
    /// responde 202, exista o no el correo. Sin proveedor de correo configurado no se envía nada.
    /// </summary>
    /// <param name="request">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [AllowAnonymous]
    [HttpPost("recover-password/code")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecoverPasswordWithCode(RecoveryCodeRequest request, CancellationToken cancellationToken)
    {
        var response = await authentication.RequestRecoveryCodeAsync(request.Email, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Restablece la contraseña con el código recibido por correo. El código vence a los minutos configurados
    /// (<c>Email:CodeValidityMinutes</c>) y se anula tras <c>Email:CodeAttempts</c> intentos. Cierra todas
    /// las sesiones abiertas.
    /// </summary>
    /// <param name="request">Correo, código y contraseña nueva.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    [AllowAnonymous]
    [HttpPost("reset-password/code")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPasswordWithCode(ResetWithCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await authentication.ResetPasswordWithCodeAsync(request.Email, request.Code, request.NewPassword, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Reenvía el enlace para confirmar el correo. La respuesta no revela si la cuenta existe.</summary>
    /// <param name="request">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Respuesta genérica.</returns>
    [AllowAnonymous]
    [HttpPost("resend-confirmation")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        var response = await authentication.RequestEmailConfirmationAsync(request.Email, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Envía un código de 6 dígitos para confirmar el correo (alternativa al enlace, por ejemplo si el enlace se abre
    /// en otro equipo). Responde 202 exista o no la cuenta; cada cuenta tiene un máximo de correos por hora.
    /// </summary>
    /// <param name="request">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>202 siempre.</returns>
    [AllowAnonymous]
    [HttpPost("resend-confirmation/code")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendConfirmationWithCode(ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        var response = await authentication.RequestConfirmationCodeAsync(request.Email, cancellationToken);

        if (response.Status)
        {
            return Accepted(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Confirma el correo con el código de 6 dígitos (vence y admite pocos intentos).</summary>
    /// <param name="request">Correo y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si quedó confirmado; 400 con un mensaje neutro si el código no sirve.</returns>
    [AllowAnonymous]
    [HttpPost("confirm-email/code")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmailWithCode(ConfirmEmailWithCodeRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await authentication.ConfirmEmailWithCodeAsync(request.Email, request.Code, cancellationToken);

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
    /// Durante el segundo paso, envía un código de respaldo al celular verificado (mensaje, llamada o WhatsApp). Un
    /// envío por desafío. Después, <c>segundo-factor</c> acepta también ese código.
    /// </summary>
    /// <param name="request">Desafío y canal.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió.</returns>
    [AllowAnonymous]
    [HttpPost("second-factor/phone")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<ResponseDestination>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChallengePhoneCode(ChallengePhoneCodeRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.SendChallengePhoneCodeAsync(new ChallengePhoneCodeCommand(request.Challenge, request.Channel), cancellationToken);
        if (result.Status)
        {
            return Ok(result);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }


    /// <summary>Confirma la cuenta mediante un enlace de un solo uso enviado al correo registrado.</summary>
    [AllowAnonymous]
    [HttpPost("confirm-email")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await authentication.ConfirmEmailAsync(request.Token, cancellationToken);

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
    /// Restablece la contraseña con el enlace del correo. El enlace vence a los minutos configurados
    /// (<c>Email:RecoveryValidityMinutes</c>) y deja de servir apenas se cambia la contraseña. Cierra todas las
    /// sesiones.
    /// </summary>
    /// <param name="request">Token y contraseña nueva.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>204 si se cambió, 400 si el token venció o la contraseña no cumple las reglas.</returns>
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await authentication.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);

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
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private SessionClient Customer()
    {
        return new(HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
    }
}