using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Estado de la protección de la cuenta, para el centro de seguridad.</summary>
/// <param name="CorreoConfirmado">El usuario confirmó su correo.</param>
/// <param name="CorreoDisponible">Hay proveedor de correo: se pueden enviar enlaces y códigos.</param>
/// <param name="MfaHabilitado">El inicio de sesión pide un código de la aplicación autenticadora.</param>
/// <param name="CodigosRecuperacionDisponibles">Códigos de recuperación sin usar (0 si MFA está apagado).</param>
/// <param name="TelefonoRegistrado">Tiene un teléfono en su perfil.</param>
/// <param name="TelefonoVerificado">El teléfono se verificó con un código.</param>
/// <param name="TelefonoEnmascarado">El teléfono con solo sus últimos dígitos visibles (por ejemplo, ••• ••• 321).</param>
/// <param name="CanalesTelefono">Canales con proveedor para verificar el teléfono (vacío si no hay ninguno).</param>
public sealed record EstadoSeguridad(
    bool CorreoConfirmado,
    bool CorreoDisponible,
    bool MfaHabilitado,
    int CodigosRecuperacionDisponibles,
    bool TelefonoRegistrado,
    bool TelefonoVerificado,
    string TelefonoEnmascarado,
    IReadOnlyList<CanalVerificacion> CanalesTelefono);

/// <summary>Pedido de un código al celular.</summary>
/// <param name="Canal">Mensaje de texto, llamada o WhatsApp.</param>
public sealed record SolicitudCodigoTelefono(CanalVerificacion Canal);

/// <summary>Evento de seguridad de la cuenta, para "Actividad reciente".</summary>
/// <param name="Accion">Código de la acción.</param>
/// <param name="Descripcion">Qué pasó, en lenguaje claro.</param>
/// <param name="Fecha">Cuándo (UTC).</param>
/// <param name="Ip">Desde qué IP, si se conoce.</param>
/// <param name="Alerta">Merece atención (intentos fallidos, bloqueo, equipo nuevo, desactivaciones).</param>
public sealed record EventoSeguridad(string Accion, string Descripcion, DateTime Fecha, string Ip, bool Alerta);

/// <summary>Datos para agregar la cuenta a la aplicación autenticadora.</summary>
/// <param name="UriOtpauth">URI <c>otpauth://totp/…</c> que se muestra como código QR.</param>
/// <param name="QrPng">El mismo QR como imagen PNG en data URI, generado en el servidor (nunca por un servicio externo).</param>
/// <param name="ClaveManual">La misma clave en grupos de cuatro, para escribirla si no se puede escanear el QR.</param>
/// <param name="Expira">Hasta cuándo (UTC) se puede confirmar el primer código.</param>
public sealed record ConfiguracionMfa(string UriOtpauth, string QrPng, string ClaveManual, DateTime Expira);

/// <summary>Códigos de recuperación recién generados. Se muestran una sola vez: la API guarda solo su hash.</summary>
/// <param name="Codigos">Códigos de un solo uso, con el formato <c>ABCDE-FGHJK</c>.</param>
public sealed record CodigosRecuperacionGenerados(IReadOnlyList<string> Codigos);

/// <summary>Código de seis dígitos de la aplicación autenticadora.</summary>
/// <param name="Codigo">Código que muestra la aplicación en este momento.</param>
public sealed record SolicitudCodigoMfa(string Codigo);

/// <summary>Desactivar MFA exige la contraseña y un código vigente (o un código de recuperación).</summary>
/// <param name="ClaveActual">Contraseña actual (reautenticación).</param>
/// <param name="Codigo">Código de la aplicación o un código de recuperación.</param>
public sealed record SolicitudDesactivarMfa(string ClaveActual, string Codigo);

/// <summary>
/// Seguridad de la cuenta del usuario que inició sesión: verificación en dos pasos (TOTP) opcional, verificación del
/// celular (respaldo) y actividad reciente.
/// </summary>
public interface ISeguridadCuentaService
{
    /// <summary>Estado de la protección de la cuenta.</summary>
    Task<ApiResponse<EstadoSeguridad>> ObtenerEstadoAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Genera una clave nueva pendiente de confirmar y devuelve la URI para el QR.</summary>
    Task<ApiResponse<ConfiguracionMfa>> IniciarConfiguracionAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Activa MFA si el primer código es correcto y entrega los códigos de recuperación.</summary>
    Task<ApiResponse<CodigosRecuperacionGenerados>> ConfirmarConfiguracionAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza los códigos de recuperación (los anteriores dejan de servir). Pide un código vigente.</summary>
    Task<ApiResponse<CodigosRecuperacionGenerados>> RegenerarCodigosAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default);

    /// <summary>Desactiva MFA tras comprobar la contraseña y un código.</summary>
    Task<ApiResponse<bool>> DesactivarAsync(Guid usuarioIdPublico, SolicitudDesactivarMfa solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pide al proveedor enviar un código al celular del perfil por el canal elegido. 409 si no hay proveedor para ese
    /// canal o el celular ya está verificado; 400 si el perfil no tiene un celular válido.
    /// </summary>
    Task<ApiResponse<DestinoRespuesta>> EnviarCodigoTelefonoAsync(Guid usuarioIdPublico, SolicitudCodigoTelefono solicitud, CancellationToken cancellationToken = default);

    /// <summary>Verifica el celular con el código recibido.</summary>
    Task<ApiResponse<bool>> VerificarTelefonoAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default);

    /// <summary>Últimos eventos de seguridad de la cuenta (inicios de sesión, intentos fallidos, cambios).</summary>
    Task<ApiResponse<IReadOnlyList<EventoSeguridad>>> ActividadAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);
}

[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class SeguridadCuentaService(
    IRepositorioUsuarios usuarios,
    IRepositorioSeguridadCuenta seguridad,
    IHasherClave hasher,
    IProtectorDatosSensibles protector,
    IServicioCorreo correo,
    IServicioVerificacion verificacion,
    IGeneradorQr qr,
    IAvisosSeguridad avisos,
    IRegistroAuditoria auditoria,
    OpcionesMfa opciones,
    TimeProvider reloj,
    ILogger<SeguridadCuentaService> logger) : ISeguridadCuentaService
{
    private const string NoEncontrado = AppResponseMessages.SharedErrors.UserNotFound;
    private const string CampoCodigo = "codigo";
    private const string CodigoIncorrecto = AppResponseMessages.SharedErrors.AuthenticatorCodeInvalid;

    /// <summary>Eventos que muestra "Actividad reciente".</summary>
    private const int CantidadActividad = 20;

    /// <inheritdoc />
    public async Task<ApiResponse<EstadoSeguridad>> ObtenerEstadoAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<EstadoSeguridad>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var codigos = usuario.MfaHabilitado ? (await seguridad.ObtenerCodigosRecuperacionDisponiblesAsync(usuario.Id, cancellationToken)).Count : 0;

        return ApiResponse<EstadoSeguridad>.Ok(new EstadoSeguridad(usuario.CorreoConfirmado, correo.Disponible, usuario.MfaHabilitado, codigos,
            !string.IsNullOrWhiteSpace(usuario.Telefono), usuario.TelefonoVerificado, PhoneHelper.Mask(usuario.Telefono),
            [.. Enum.GetValues<CanalVerificacion>().Where(verificacion.EstaDisponible)]), AppResponseMessages.EndpointOperations.SeguridadCuentaEstado, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaEstado);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ConfiguracionMfa>> IniciarConfiguracionAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<ConfiguracionMfa>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (usuario.MfaHabilitado)
        {
            return ApiResponse<ConfiguracionMfa>.Conflict(AppResponseMessages.BusinessErrors.Conflict001, AppResponseCodes.Messages.BusinessErrors.Conflict001);
        }

        // Cada intento genera una clave nueva: una anterior que no se confirmó deja de servir.
        var secreto = Totp.CrearSecreto();
        var expira = Ahora().AddMinutes(opciones.MinutosConfiguracion);
        usuario.SecretoTotpPendienteProtegido = protector.Proteger(secreto);
        usuario.TotpPendienteExpira = expira;
        await usuarios.GuardarCambiosAsync(cancellationToken);

        var uri = Totp.CrearUriProvisionamiento(opciones.Emisor, usuario.Correo, secreto);
        var imagen = "data:image/png;base64," + Convert.ToBase64String(qr.GenerarPng(uri));

        return ApiResponse<ConfiguracionMfa>.Ok(new ConfiguracionMfa(uri, imagen, Agrupar(secreto), expira), AppResponseMessages.EndpointOperations.SeguridadCuentaIniciarMfa, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaIniciarMfa);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CodigosRecuperacionGenerados>> ConfirmarConfiguracionAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<CodigosRecuperacionGenerados>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (usuario.MfaHabilitado)
        {
            return ApiResponse<CodigosRecuperacionGenerados>.Conflict(AppResponseMessages.BusinessErrors.Conflict002, AppResponseCodes.Messages.BusinessErrors.Conflict002);
        }

        var ahora = Ahora();
        if (usuario.SecretoTotpPendienteProtegido is null || usuario.TotpPendienteExpira is not { } expira || expira <= ahora)
        {
            return ApiResponse<CodigosRecuperacionGenerados>.Conflict(AppResponseMessages.BusinessErrors.Conflict003, AppResponseCodes.Messages.BusinessErrors.Conflict003);
        }

        var secreto = protector.Desproteger(usuario.SecretoTotpPendienteProtegido);
        if (!Totp.IntentarValidar(secreto, CodigosVerificacion.Normalizar(solicitud?.Codigo), ahora, null, out var intervalo))
        {
            return ApiResponse<CodigosRecuperacionGenerados>.Invalid(CampoCodigo, AppResponseMessages.SharedErrors.AuthenticatorCodeInvalidClock, AppResponseCodes.Messages.SharedErrors.AuthenticatorCodeInvalidClock);
        }

        usuario.SecretoTotpProtegido = usuario.SecretoTotpPendienteProtegido;
        usuario.SecretoTotpPendienteProtegido = null;
        usuario.TotpPendienteExpira = null;
        usuario.UltimoIntervaloTotpAceptado = intervalo;
        usuario.MfaHabilitado = true;
        var codigos = await GenerarCodigosAsync(usuario, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message007, usuario.IdPublico);
        }
        await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.VerificacionDosPasosActivada, Ahora(), cancellationToken);

        return ApiResponse<CodigosRecuperacionGenerados>.Ok(codigos, AppResponseMessages.EndpointOperations.SeguridadCuentaConfirmarMfa, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaConfirmarMfa);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CodigosRecuperacionGenerados>> RegenerarCodigosAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<CodigosRecuperacionGenerados>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (!usuario.MfaHabilitado)
        {
            return ApiResponse<CodigosRecuperacionGenerados>.Conflict(AppResponseMessages.BusinessErrors.Conflict004, AppResponseCodes.Messages.BusinessErrors.Conflict004);
        }

        if (!await ValidarTotpAsync(usuario, solicitud?.Codigo, cancellationToken))
        {
            return ApiResponse<CodigosRecuperacionGenerados>.Invalid(CampoCodigo, CodigoIncorrecto, AppResponseCodes.Messages.SharedErrors.AuthenticatorCodeInvalid);
        }

        var codigos = await GenerarCodigosAsync(usuario, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message008, usuario.IdPublico);
        }
        await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.CodigosRecuperacionNuevos, Ahora(), cancellationToken);

        return ApiResponse<CodigosRecuperacionGenerados>.Ok(codigos, AppResponseMessages.EndpointOperations.SeguridadCuentaRegenerarCodigos, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaRegenerarCodigos);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> DesactivarAsync(Guid usuarioIdPublico, SolicitudDesactivarMfa solicitud, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<bool>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var resultado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo || !usuario.MfaHabilitado)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict005, AppResponseCodes.Messages.BusinessErrors.Conflict005);
            }

            if (!hasher.Verificar(usuario.PasswordHash, solicitud?.ClaveActual ?? string.Empty))
            {
                return ApiResponse<bool>.Invalid("claveActual", AppResponseMessages.BusinessErrors.Validation004, AppResponseCodes.Messages.BusinessErrors.Validation004);
            }

            var codigoValido = CodigosRecuperacion.TieneFormato(solicitud?.Codigo)
                ? await UsarCodigoRecuperacionAsync(usuario, solicitud.Codigo, cancellationToken)
                : await ValidarTotpAsync(usuario, solicitud?.Codigo, cancellationToken);
            if (!codigoValido)
            {
                return ApiResponse<bool>.Invalid(CampoCodigo, AppResponseMessages.BusinessErrors.Validation005, AppResponseCodes.Messages.BusinessErrors.Validation005);
            }

            usuario.MfaHabilitado = false;
            usuario.SecretoTotpProtegido = null;
            usuario.SecretoTotpPendienteProtegido = null;
            usuario.TotpPendienteExpira = null;
            usuario.UltimoIntervaloTotpAceptado = null;
            await seguridad.EliminarCodigosRecuperacionAsync(usuario.Id, cancellationToken);
            await seguridad.InvalidarDesafiosAsync(usuario.Id, Ahora(), cancellationToken);
            await usuarios.GuardarCambiosAsync(cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);

        if (resultado.Status)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message009, usuario.IdPublico);
            await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.VerificacionDosPasosDesactivada, Ahora(), cancellationToken);
        }

        return resultado;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DestinoRespuesta>> EnviarCodigoTelefonoAsync(Guid usuarioIdPublico, SolicitudCodigoTelefono solicitud, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<DestinoRespuesta>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (usuario.TelefonoVerificado)
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict006, AppResponseCodes.Messages.BusinessErrors.Conflict006);
        }

        if (PhoneHelper.ToE164(usuario.Telefono) is not { } destino)
        {
            return ApiResponse<DestinoRespuesta>.Invalid("telefono", AppResponseMessages.BusinessErrors.Validation006, AppResponseCodes.Messages.BusinessErrors.Validation006);
        }

        var canal = solicitud?.Canal ?? CanalVerificacion.Sms;
        if (!Enum.IsDefined(canal) || !verificacion.EstaDisponible(canal))
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict007, AppResponseCodes.Messages.BusinessErrors.Conflict007);
        }

        if (!await verificacion.EnviarCodigoAsync(destino, canal, cancellationToken))
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict008, AppResponseCodes.Messages.BusinessErrors.Conflict008);
        }

        return ApiResponse<DestinoRespuesta>.Ok(new DestinoRespuesta(PhoneHelper.Mask(usuario.Telefono)), AppResponseMessages.EndpointOperations.SeguridadCuentaEnviarCodigoTelefono, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaEnviarCodigoTelefono);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> VerificarTelefonoAsync(Guid usuarioIdPublico, SolicitudCodigoMfa solicitud, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<bool>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        if (PhoneHelper.ToE164(usuario.Telefono) is not { } destino)
        {
            return ApiResponse<bool>.Invalid("telefono", AppResponseMessages.BusinessErrors.Validation007, AppResponseCodes.Messages.BusinessErrors.Validation007);
        }

        var codigo = CodigosVerificacion.Normalizar(solicitud?.Codigo);
        if (codigo.Length != 6 || !await verificacion.ComprobarCodigoAsync(destino, codigo, cancellationToken))
        {
            return ApiResponse<bool>.Invalid(CampoCodigo, AppResponseMessages.BusinessErrors.Validation008, AppResponseCodes.Messages.BusinessErrors.Validation008);
        }

        usuario.TelefonoVerificado = true;
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.TelefonoVerificado, Ahora(), cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EventoSeguridad>>> ActividadAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<IReadOnlyList<EventoSeguridad>>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var eventos = await auditoria.RecientesAsync(usuario.Id, AccionesAuditoria.PrefijoCuenta, CantidadActividad, cancellationToken);

        return ApiResponse<IReadOnlyList<EventoSeguridad>>.Ok([.. eventos.Select(e => new EventoSeguridad(e.Accion, Describir(e), e.Fecha, e.Ip, EsAlerta(e.Accion)))], AppResponseMessages.EndpointOperations.SeguridadCuentaActividad, AppResponseCodes.Messages.EndpointOperations.SeguridadCuentaActividad);
    }

    /// <summary>Texto claro de cada evento de seguridad.</summary>
    private static string Describir(Auditoria evento)
    {
        return evento.Accion switch
        {
            AccionesAuditoria.SesionIniciada => AppResponseMessages.SecurityActivity.SignedIn,
            AccionesAuditoria.SesionNuevoEquipo => AppResponseMessages.SecurityActivity.NewDevice,
            AccionesAuditoria.IntentoFallido => evento.Detalle?.Contains("codigo", StringComparison.Ordinal) == true
                ? AppResponseMessages.SecurityActivity.IncorrectCode
                : AppResponseMessages.SecurityActivity.IncorrectCredential,
            AccionesAuditoria.CuentaBloqueada => AppResponseMessages.SecurityActivity.AccountLocked,
            AccionesAuditoria.ClaveCambiada => AppResponseMessages.SecurityActivity.CredentialChanged,
            AccionesAuditoria.CorreoConfirmado => AppResponseMessages.SecurityActivity.EmailConfirmed,
            AccionesAuditoria.VerificacionActivada => AppResponseMessages.SecurityActivity.MfaEnabled,
            AccionesAuditoria.VerificacionDesactivada => AppResponseMessages.SecurityActivity.MfaDisabled,
            AccionesAuditoria.CodigosNuevos => AppResponseMessages.SecurityActivity.RecoveryCodesCreated,
            AccionesAuditoria.Reautenticacion => AppResponseMessages.SecurityActivity.Reauthenticated,
            AccionesAuditoria.TelefonoVerificado => AppResponseMessages.SecurityActivity.PhoneVerified,
            AccionesAuditoria.AccesoRestablecido => AppResponseMessages.SecurityActivity.AccessRestored,
            _ => AppResponseMessages.SecurityActivity.SecurityChange
        };
    }

    private static bool EsAlerta(string accion)
    {
        return accion is AccionesAuditoria.IntentoFallido or AccionesAuditoria.CuentaBloqueada or AccionesAuditoria.SesionNuevoEquipo
            or AccionesAuditoria.VerificacionDesactivada or AccionesAuditoria.AccesoRestablecido;
    }

    /// <summary>Valida un TOTP del secreto activo y registra el intervalo para que no se pueda reutilizar.</summary>
    private async Task<bool> ValidarTotpAsync(Usuario usuario, string codigo, CancellationToken cancellationToken)
    {
        if (usuario.SecretoTotpProtegido is null)
        {
            return false;
        }

        var secreto = protector.Desproteger(usuario.SecretoTotpProtegido);
        if (!Totp.IntentarValidar(secreto, CodigosVerificacion.Normalizar(codigo), Ahora(), usuario.UltimoIntervaloTotpAceptado, out var intervalo))
        {
            return false;
        }

        return await usuarios.ConsumirIntervaloTotpAsync(usuario, intervalo, cancellationToken);
    }

    /// <summary>Marca como usado un código de recuperación del usuario, si coincide.</summary>
    private async Task<bool> UsarCodigoRecuperacionAsync(Usuario usuario, string codigo, CancellationToken cancellationToken)
    {
        var hash = CodigosRecuperacion.Hash(codigo);
        return await seguridad.ConsumirCodigoRecuperacionAsync(usuario.Id, hash, Ahora(), cancellationToken);
    }

    private async Task<CodigosRecuperacionGenerados> GenerarCodigosAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        var codigos = CodigosRecuperacion.Generar(opciones.CantidadCodigosRecuperacion);
        await seguridad.ReemplazarCodigosRecuperacionAsync(usuario.Id, codigos.Select(CodigosRecuperacion.Hash), cancellationToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);

        return new CodigosRecuperacionGenerados(codigos);
    }

    /// <summary>La clave Base32 en grupos de cuatro letras (más fácil de copiar a mano).</summary>
    private static string Agrupar(string secreto)
    {
        return string.Join(' ', Enumerable.Range(0, (secreto.Length + 3) / 4).Select(i => secreto.Substring(i * 4, Math.Min(4, secreto.Length - i * 4))));
    }

    private DateTime Ahora()
    {
        return reloj.GetUtcNow().UtcDateTime;
    }
}