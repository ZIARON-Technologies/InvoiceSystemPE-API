using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Registro, inicio y cierre de sesión, renovación y cambio de empresa.
/// </summary>
public interface IAutenticacionService
{
    /// <summary>
    /// Crea el usuario con su propia cuenta, sin abrir una sesión.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<object>> RegistrarAsync(SolicitudRegistro solicitud, CancellationToken cancellationToken = default);

    /// <summary>Inicia sesión con datos listos para responder y el token de refresco reservado para la cookie.</summary>
    Task<ApiResponse<object>> IniciarSesionPublicaAsync(SolicitudInicioSesion solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Completa el segundo factor y prepara la respuesta de sesión.</summary>
    Task<ApiResponse<object>> VerificarSegundoFactorPublicoAsync(SolicitudSegundoFactor solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Renueva la sesión y prepara la respuesta pública.</summary>
    Task<ApiResponse<object>> RenovarPublicaAsync(string tokenRefresco, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Cambia la empresa y prepara la respuesta pública.</summary>
    Task<ApiResponse<object>> CambiarEmpresaPublicaAsync(string tokenRefresco, Guid empresaIdPublico, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida las credenciales y abre una sesión con la empresa activa que corresponda.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Sesion>> IniciarSesionAsync(SolicitudInicioSesion solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia el token de refresco por uno nuevo y un token de acceso nuevo (rotación).
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Sesion>> RenovarAsync(string tokenRefresco, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revoca la sesión de este navegador. No falla si el token no existe.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task CerrarSesionAsync(string tokenRefresco, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pasa la sesión a otra empresa del usuario (nuevo token de acceso y de refresco).
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Sesion>> CambiarEmpresaAsync(string tokenRefresco, Guid empresaIdPublico, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario ("Elige tu empresa"), las usadas más recientemente primero, de a <paramref name="top"/>
    /// por página (<paramref name="pagina"/> empieza en 1).
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<PaginaEmpresasResponse>> BuscarEmpresasAsync(Guid usuarioIdPublico, string texto, int top, int pagina = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el sistema puede enviar correos (hay proveedor configurado). Es un dato general, igual para todos: no
    /// revela si un correo tiene cuenta. La pantalla de recuperar contraseña lo usa para avisar cuando no llegarán.
    /// </summary>
    bool CorreoActivo
    {
        get;
    }

    /// <summary>
    /// Solicita un enlace de restablecimiento. Nunca revela si el correo tiene cuenta.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<object>> SolicitarRecuperacionAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>Solicita otro enlace de confirmación sin revelar si la cuenta existe o ya está confirmada.</summary>
    Task<ApiResponse<object>> SolicitarConfirmacionCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>Confirma una dirección de correo usando un enlace de un solo uso.</summary>
    Task<ApiResponse<bool>> ConfirmarCorreoAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Abre el enlace de recuperación o de invitación: el token del correo deja de servir y se entrega otro, válido solo
    /// unos minutos para el formulario abierto. Así el mismo enlace no se puede abrir dos veces.
    /// </summary>
    /// <param name="token">Token del enlace del correo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El token del formulario, o un error si el enlace venció o ya se usó.</returns>
    Task<ApiResponse<EnlaceRecuperacionAbierto>> AbrirEnlaceRecuperacionAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Restablece la contraseña usando un enlace de un solo uso y cierra todas las sesiones.</summary>
    Task<ApiResponse<bool>> RestablecerClaveAsync(string token, string claveNueva, CancellationToken cancellationToken = default);

    /// <summary>
    /// Segundo paso del inicio de sesión con MFA: valida el código de la aplicación (o un código de recuperación)
    /// contra el desafío que entregó <see cref="IniciarSesionAsync"/> y, si es correcto, abre la sesión.
    /// </summary>
    Task<ApiResponse<Sesion>> VerificarSegundoFactorAsync(SolicitudSegundoFactor solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Envía por correo un código de seis dígitos para restablecer la contraseña. Responde igual exista o no el correo.</summary>
    Task<ApiResponse<object>> SolicitarCodigoRecuperacionAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>Restablece la contraseña con el código enviado por correo (alternativa al enlace).</summary>
    Task<ApiResponse<bool>> RestablecerClaveConCodigoAsync(string correo, string codigo, string claveNueva, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía un código de 6 dígitos para confirmar el correo (alternativa al enlace). No revela si el correo existe y
    /// respeta el límite de correos por hora de la cuenta.
    /// </summary>
    /// <param name="correo">Correo de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al procesar el pedido.</returns>
    Task<ApiResponse<object>> SolicitarCodigoConfirmacionAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Durante el segundo paso, envía un código de respaldo al celular verificado (una vez por desafío). Después, el
    /// segundo paso también acepta ese código.
    /// </summary>
    /// <param name="solicitud">Desafío y canal.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El celular enmascarado al que se envió, o el motivo del rechazo.</returns>
    Task<ApiResponse<DestinoRespuesta>> EnviarCodigoTelefonoDesafioAsync(SolicitudCodigoTelefonoDesafio solicitud, CancellationToken cancellationToken = default);

    /// <summary>Confirma el correo con el código recibido.</summary>
    /// <param name="correo">Correo de la cuenta.</param>
    /// <param name="codigo">Código de 6 dígitos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Correcto, o error en el campo <c>codigo</c> con un mensaje neutro.</returns>
    Task<ApiResponse<bool>> ConfirmarCorreoConCodigoAsync(string correo, string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a pedir la contraseña (y el código, si tiene verificación en dos pasos) antes de una acción crítica.
    /// Devuelve un token de acceso de la misma sesión y empresa que marca la hora de la reautenticación; los fallos
    /// suman al bloqueo progresivo.
    /// </summary>
    /// <param name="usuarioIdPublico">Usuario de la sesión.</param>
    /// <param name="sesion">Identificador de la sesión (claim <c>sid</c>).</param>
    /// <param name="empresaIdPublico">Empresa activa de la sesión, si tiene.</param>
    /// <param name="solicitud">Contraseña y código.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token de acceso nuevo o el motivo del rechazo.</returns>
    Task<ApiResponse<TokenReautenticado>> ReautenticarAsync(Guid usuarioIdPublico, Guid sesion, Guid? empresaIdPublico, SolicitudReautenticacion solicitud, CancellationToken cancellationToken = default);
}