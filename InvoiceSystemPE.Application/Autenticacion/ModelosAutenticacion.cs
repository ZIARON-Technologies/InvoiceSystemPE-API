using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Autenticacion;

public sealed record SolicitudRegistro(string Nombres, string ApellidoPaterno, string ApellidoMaterno, string Correo, string Clave);

public sealed record SolicitudInicioSesion(string Correo, string Clave);

/// <summary>
/// Datos del cliente (navegador) que abre la sesión; se guardan con el token de refresco.
/// </summary>
public sealed record ClienteSesion(string Ip, string Navegador);

/// <summary>Contraseña actual y, si la cuenta tiene verificación en dos pasos, su código.</summary>
/// <param name="Clave">Contraseña actual.</param>
/// <param name="Codigo">Código de la aplicación o de recuperación (solo con verificación en dos pasos).</param>
public sealed record SolicitudReautenticacion(string Clave, string Codigo);

/// <summary>
/// Enlace de recuperación ya abierto: el token del correo dejó de servir y este lo reemplaza, solo para el formulario
/// abierto y por pocos minutos.
/// </summary>
/// <param name="Token">Token del formulario (solo en memoria del navegador).</param>
/// <param name="Expira">Vencimiento UTC del formulario.</param>
public sealed record EnlaceRecuperacionAbierto(string Token, DateTime Expira);

/// <summary>
/// Datos del usuario en la sesión. <see cref="DebeCambiarClave"/> indica que entró con una contraseña temporal.
/// </summary>
public sealed record UsuarioSesion(Guid IdPublico, string Nombres, string ApellidoPaterno, string ApellidoMaterno, string Correo, bool CorreoConfirmado, bool DebeCambiarClave)
{
    /// <summary>
    /// Su contraseña tiene más días que el plazo configurado (<c>SeguridadCuenta:DiasRecordatorioCambioClave</c>): el
    /// frontend le recomienda cambiarla, sin obligarlo.
    /// </summary>
    public bool RecomendarCambioClave { get; init; }
}

/// <summary>
/// Empresa activa, el perfil del usuario en ella y los permisos que le da.
/// </summary>
public sealed record EmpresaSesion(Guid IdPublico, string Ruc, string RazonSocial, string Perfil, IReadOnlyList<string> Permisos)
{
    /// <summary>Es el propietario de la cuenta dueña de la empresa (el único que ve y paga el plan).</summary>
    public bool EsPropietario { get; init; }

    /// <summary>La configuración inicial está completa: la empresa tiene una serie activa y el certificado digital y el usuario SOL configurados.</summary>
    public bool ConfiguracionCompleta { get; init; }
}

/// <summary>
/// Sesión abierta. <see cref="TokenRefresco"/> lo pone la API en una cookie HttpOnly y nunca va en el cuerpo
/// de la respuesta. <see cref="TotalEmpresas"/>: empresas a las que tiene acceso el usuario; si son varias y
/// <see cref="Empresa"/> es null, el frontend le pide elegir con cuál trabajar.
/// </summary>
public sealed record Sesion(
    string AccessToken,
    DateTime AccessTokenExpira,
    string TokenRefresco,
    DateTime TokenRefrescoExpira,
    UsuarioSesion Usuario,
    EmpresaSesion Empresa,
    int TotalEmpresas);

public enum ErrorAutenticacion
{
    /// <summary>
    /// Datos que no cumplen las reglas (detalle en los errores por campo).
    /// </summary>
    DatosInvalidos = 1,
    CorreoRegistrado,
    CredencialesInvalidas,
    /// <summary>
    /// Demasiados intentos fallidos: bloqueada por unos minutos.
    /// </summary>
    CuentaBloqueada,
    CorreoSinConfirmar,
    CuentaInactiva,
    /// <summary>
    /// Token de refresco inexistente, vencido o revocado: hay que volver a iniciar sesión.
    /// </summary>
    SesionInvalida,
    /// <summary>
    /// La sesión se cerró porque el usuario inició sesión en otro navegador o dispositivo.
    /// </summary>
    SesionReemplazada,

    /// <summary>El código del segundo factor no es correcto.</summary>
    SegundoFactorInvalido,

    /// <summary>El desafío MFA no existe, venció, ya se usó o agotó sus intentos.</summary>
    DesafioVencido,

    /// <summary>No se puede enviar un código al celular de respaldo (sin celular verificado o sin proveedor).</summary>
    RespaldoNoDisponible,
    EmpresaNoPermitida
}

/// <summary>Desafío temporal que se entrega después de una contraseña correcta cuando la cuenta tiene MFA.</summary>
/// <param name="Desafio">Identificador del desafío (no da acceso por sí solo).</param>
/// <param name="Expira">Vencimiento UTC del desafío.</param>
/// <param name="TelefonoEnmascarado">Celular verificado (solo sus últimos dígitos) si se puede usar de respaldo; si no, null.</param>
/// <param name="CanalesTelefono">Canales disponibles para enviar un código a ese celular (vacío si no hay respaldo).</param>
public sealed record DesafioSegundoFactor(Guid Desafio, DateTime Expira, string TelefonoEnmascarado = null, IReadOnlyList<CanalVerificacion> CanalesTelefono = null);

/// <summary>Pedido de un código al celular verificado durante el segundo paso.</summary>
/// <param name="Desafio">Desafío recibido al validar la contraseña.</param>
/// <param name="Canal">Mensaje de texto, llamada o WhatsApp.</param>
public sealed record SolicitudCodigoTelefonoDesafio(Guid Desafio, CanalVerificacion Canal);

/// <summary>Código del segundo factor para completar el inicio de sesión.</summary>
/// <param name="Desafio">Desafío recibido al validar la contraseña.</param>
/// <param name="Codigo">Seis dígitos de la aplicación autenticadora o un código de recuperación.</param>
public sealed record SolicitudSegundoFactor(Guid Desafio, string Codigo);

/// <summary>Empresa visible en el selector del usuario.</summary>
public sealed record EmpresaResponse(Guid IdPublico, string Ruc, string RazonSocial, string Perfil);

/// <summary>Página de empresas visibles para el usuario.</summary>
public sealed record PaginaEmpresasResponse(IReadOnlyList<EmpresaResponse> Items, int Total);

/// <summary>Token renovado tras confirmar nuevamente la identidad.</summary>
public sealed record TokenReautenticado(string AccessToken, DateTime AccessTokenExpira);

/// <summary>Datos de la sesión expuestos al cliente; el token de refresco solo se usa para la cookie.</summary>
public sealed record SesionDatos(string AccessToken, DateTime ExpiraEl, UsuarioSesion Usuario, EmpresaSesion Empresa, int TotalEmpresas)
{
    /// <summary>Token reservado para la cookie segura.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string RefreshToken { get; init; }

    /// <summary>Vencimiento del token reservado para la cookie segura.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime RefreshTokenExpires { get; init; }
}

/// <summary>Datos públicos del desafío previo a completar el segundo factor.</summary>
public sealed record DesafioSegundoFactorDatos(bool RequiereSegundoFactor, Guid Desafio, DateTime ExpiraEl, string TelefonoEnmascarado, IReadOnlyList<CanalVerificacion> CanalesTelefono);