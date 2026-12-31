using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Registro, inicio y cierre de sesión, renovación y cambio de empresa.
/// </summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Crea el usuario con su propia cuenta, sin abrir una sesión.
    /// </summary>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<object>> RegisterAsync(SignUpCommand request, CancellationToken cancellationToken = default);

    /// <summary>Inicia sesión con datos listos para responder y el token de refresco reservado para la cookie.</summary>
    Task<ApiResponse<object>> PublicSignInAsync(SignInCommand request, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>Completa el segundo factor y prepara la respuesta de sesión.</summary>
    Task<ApiResponse<object>> VerifyPublicSecondFactorAsync(SecondFactorCommand request, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>Renueva la sesión y prepara la respuesta pública.</summary>
    Task<ApiResponse<object>> RenewPublicAsync(string refreshToken, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>Cambia la empresa y prepara la respuesta pública.</summary>
    Task<ApiResponse<object>> ChangePublicCompanyAsync(string refreshToken, Guid companyPublicId, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida las credenciales y abre una sesión con la empresa activa que corresponda.
    /// </summary>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Session>> SignInAsync(SignInCommand request, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia el token de refresco por uno nuevo y un token de acceso nuevo (rotación).
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Session>> RenewAsync(string refreshToken, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revoca la sesión de este navegador. No falla si el token no existe.
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SignOutAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pasa la sesión a otra empresa del usuario (nuevo token de acceso y de refresco).
    /// </summary>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="companyPublicId">Valor de entrada 'companyPublicId'.</param>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Session>> ChangeCompanyAsync(string refreshToken, Guid companyPublicId, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario ("Elige tu empresa"), las usadas más recientemente primero, de a <paramref name="top"/>
    /// por página (<paramref name="page"/> empieza en 1).
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyPageResponse>> SearchCompaniesAsync(Guid userPublicId, string text, int top, int page = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el sistema puede enviar correos (hay proveedor configurado). Es un dato general, igual para todos: no
    /// revela si un correo tiene cuenta. La pantalla de recuperar contraseña lo usa para avisar cuando no llegarán.
    /// </summary>
    bool ActiveEmail
    {
        get;
    }

    /// <summary>
    /// Solicita un enlace de restablecimiento. Nunca revela si el correo tiene cuenta.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<object>> RequestRecoveryAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Solicita otro enlace de confirmación sin revelar si la cuenta existe o ya está confirmada.</summary>
    Task<ApiResponse<object>> RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Confirma una dirección de correo usando un enlace de un solo uso.</summary>
    Task<ApiResponse<bool>> ConfirmEmailAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Restablece la contraseña usando un enlace de un solo uso y cierra todas las sesiones.</summary>
    Task<ApiResponse<bool>> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Segundo paso del inicio de sesión con MFA: valida el código de la aplicación (o un código de recuperación)
    /// contra el desafío que entregó <see cref="SignInAsync"/> y, si es correcto, abre la sesión.
    /// </summary>
    Task<ApiResponse<Session>> VerifySecondFactorAsync(SecondFactorCommand request, SessionClient client, CancellationToken cancellationToken = default);

    /// <summary>Envía por correo un código de seis dígitos para restablecer la contraseña. Responde igual exista o no el correo.</summary>
    Task<ApiResponse<object>> RequestRecoveryCodeAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Restablece la contraseña con el código enviado por correo (alternativa al enlace).</summary>
    Task<ApiResponse<bool>> ResetPasswordWithCodeAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía un código de 6 dígitos para confirmar el correo (alternativa al enlace). No revela si el correo existe y
    /// respeta el límite de correos por hora de la cuenta.
    /// </summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al procesar el pedido.</returns>
    Task<ApiResponse<object>> RequestConfirmationCodeAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Durante el segundo paso, envía un código de respaldo al celular verificado (una vez por desafío). Después, el
    /// segundo paso también acepta ese código.
    /// </summary>
    /// <param name="request">Desafío y canal.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió, o el motivo del rechazo.</returns>
    Task<ApiResponse<ResponseDestination>> SendChallengePhoneCodeAsync(ChallengePhoneCodeCommand request, CancellationToken cancellationToken = default);

    /// <summary>Confirma el correo con el código recibido.</summary>
    /// <param name="email">Correo de la cuenta.</param>
    /// <param name="code">Código de 6 dígitos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Correcto, o error en el campo <c>codigo</c> con un mensaje neutro.</returns>
    Task<ApiResponse<bool>> ConfirmEmailWithCodeAsync(string email, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a pedir la contraseña (y el código, si tiene verificación en dos pasos) antes de una acción crítica.
    /// Devuelve un token de acceso de la misma sesión y empresa que marca la hora de la reautenticación; los fallos
    /// suman al bloqueo progresivo.
    /// </summary>
    /// <param name="userPublicId">Usuario de la sesión.</param>
    /// <param name="session">Identificador de la sesión (claim <c>sid</c>).</param>
    /// <param name="companyPublicId">Empresa activa de la sesión, si tiene.</param>
    /// <param name="request">Contraseña y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token de acceso nuevo o el motivo del rechazo.</returns>
    Task<ApiResponse<ReauthenticatedToken>> ReauthenticateAsync(Guid userPublicId, Guid session, Guid? companyPublicId, ReauthenticationRequest request, CancellationToken cancellationToken = default);
}