using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Autenticacion;

public sealed record SolicitudRegistro(string Nombres, string Apellidos, string Correo, string Clave);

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
/// Datos del usuario en la sesión. <see cref="DebeCambiarClave"/>: entró con una contraseña temporal.
/// <see cref="DemoExpira"/>: es un visitante de la demo y su demo vence a esa hora (UTC); null en cuentas reales.
/// </summary>
public sealed record UsuarioSesion(Guid IdPublico, string Nombres, string Apellidos, string Correo, bool CorreoConfirmado, bool DebeCambiarClave, DateTime? DemoExpira = null);

/// <summary>
/// Empresa activa, el perfil del usuario en ella y los permisos que le da.
/// </summary>
public sealed record EmpresaSesion(Guid IdPublico, string Ruc, string RazonSocial, string Perfil, IReadOnlyList<string> Permisos);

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

/// <summary>
/// Resultado de una operación de autenticación: el valor o el motivo del rechazo.
/// </summary>
public sealed class ResultadoAutenticacion<T>
{
    private ResultadoAutenticacion(T valor, ErrorAutenticacion? error, IReadOnlyDictionary<string, string> errores, DateTime? bloqueadoHasta, DesafioSegundoFactor desafio = null)
    {
        Desafio = desafio;
        Valor = valor;
        Error = error;
        Errores = errores ?? new Dictionary<string, string>();
        BloqueadoHasta = bloqueadoHasta;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public T Valor {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ErrorAutenticacion? Error {
        get;
    }

    /// <summary>Errores por campo (nombre del campo → mensaje) cuando el error es <see cref="ErrorAutenticacion.DatosInvalidos"/>.</summary>
    public IReadOnlyDictionary<string, string> Errores {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? BloqueadoHasta {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <summary>
    /// Si no es nulo, la contraseña fue correcta pero falta el segundo factor: no hay sesión todavía.
    /// </summary>
    public DesafioSegundoFactor Desafio {
        get;
    }

    public bool Exito {
        get {
            return Error is null;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoAutenticacion<T> Ok(T valor)
    {
        return new(valor, null, null, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="error">Valor de entrada 'error'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoAutenticacion<T> Falla(ErrorAutenticacion error)
    {
        return new(default, error, null, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoAutenticacion<T> Invalido(IReadOnlyDictionary<string, string> errores)
    {
        return new(default, ErrorAutenticacion.DatosInvalidos, errores, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="hasta">Valor de entrada 'hasta'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoAutenticacion<T> Bloqueada(DateTime hasta)
    {
        return new(default, ErrorAutenticacion.CuentaBloqueada, null, hasta);
    }

    /// <summary>La contraseña es correcta y falta el segundo factor.</summary>
    public static ResultadoAutenticacion<T> SegundoFactor(DesafioSegundoFactor desafio)
    {
        return new(default, null, null, null, desafio);
    }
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