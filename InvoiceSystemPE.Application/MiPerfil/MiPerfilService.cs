using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.MiPerfil;

public sealed record DatosPerfil(string Nombres, string ApellidoPaterno, string ApellidoMaterno, string Telefono);

public sealed record CambioClave(string ClaveActual, string ClaveNueva);

public sealed record PerfilUsuario(
    Guid IdPublico,
    string Nombres,
    string ApellidoPaterno,
    string ApellidoMaterno,
    string Correo,
    string Telefono,
    bool CorreoConfirmado,
    DateTime CreadoEl,
    DateTime? UltimoAcceso);

/// <summary>
/// "Mi perfil": datos de la persona que usa el sistema y cambio de contraseña. Los datos que van en los
/// comprobantes son de la empresa y del cliente, no del usuario: por eso aquí no se pide DNI ni dirección.
/// </summary>
public interface IMiPerfilService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia la contraseña y cierra las demás sesiones (se mantiene la de este navegador).
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cambio">Valor de entrada 'cambio'.</param>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string tokenRefresco, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class MiPerfilService(IRepositorioUsuarios usuarios, IRepositorioSeguridadCuenta seguridad, IHasherClave hasher, IHistorialClaves historialClaves, IAvisosSeguridad avisos, TimeProvider reloj) : IMiPerfilService
{

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>
    private const string NoEncontrado = AppResponseMessages.SharedErrors.UserNotFound;

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);

        return usuario is null ? ApiResponse<PerfilUsuario>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound) : ApiResponse<PerfilUsuario>.Ok(Mapear(usuario), AppResponseMessages.EndpointOperations.MiPerfilObtener, AppResponseCodes.Messages.EndpointOperations.MiPerfilObtener);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default)
    {
        var nombres = TextHelper.Clean(datos.Nombres);
        var apellidoPaterno = TextHelper.Clean(datos.ApellidoPaterno);
        var apellidoMaterno = TextHelper.Clean(datos.ApellidoMaterno);
        var telefono = TextHelper.Clean(datos.Telefono);

        var errores = new ValidationErrors();
        if (nombres is null)
        {
            errores.SetError("nombres", AppResponseMessages.BusinessErrors.Validation059, AppResponseCodes.Messages.BusinessErrors.Validation059);
        }
        else
        {
            if (nombres.Length > ReglasCuenta.NombreMaximo)
            {
                errores.SetError("nombres", AppResponseMessages.Dynamic.MaximumCharacters(ReglasCuenta.NombreMaximo), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
        ReglasCuenta.ValidarApellidos(errores, apellidoPaterno, apellidoMaterno, AppResponseMessages.ValidationFragments.YourPossessive);
        if (telefono is not null && !TextHelper.IsValidPhone(telefono))
        {
            errores.SetError("telefono", AppResponseMessages.BusinessErrors.Validation060, AppResponseCodes.Messages.BusinessErrors.Validation060);
        }

        if (errores.Count > 0)
        {
            return ApiResponse<PerfilUsuario>.Invalid(errores);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<PerfilUsuario>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        usuario.Nombres = nombres;
        usuario.ApellidoPaterno = apellidoPaterno;
        usuario.ApellidoMaterno = apellidoMaterno;
        if (!string.Equals(PhoneHelper.ToE164(usuario.Telefono), PhoneHelper.ToE164(telefono), StringComparison.Ordinal))
        {
            // Un celular distinto hay que volver a verificarlo.
            usuario.TelefonoVerificado = false;
        }

        usuario.Telefono = telefono;
        await usuarios.GuardarCambiosAsync(cancellationToken);

        return ApiResponse<PerfilUsuario>.Ok(Mapear(usuario), AppResponseMessages.EndpointOperations.MiPerfilActualizar, AppResponseCodes.Messages.EndpointOperations.MiPerfilActualizar);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cambio">Valor de entrada 'cambio'.</param>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string tokenRefresco, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<bool>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.UserNotFound);
        }

        var (Mensaje, Codigo) = ReglasCuenta.ValidarClaveConCodigo(cambio.ClaveNueva);
        if (Mensaje is { } error)
        {
            return ApiResponse<bool>.Invalid("claveNueva", error, Codigo);
        }

        if (cambio.ClaveNueva == cambio.ClaveActual)
        {
            return ApiResponse<bool>.Invalid("claveNueva", AppResponseMessages.BusinessErrors.Validation061, AppResponseCodes.Messages.BusinessErrors.Validation061);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo || !hasher.Verificar(usuario.PasswordHash, cambio.ClaveActual ?? string.Empty))
            {
                return ApiResponse<bool>.Invalid("claveActual", AppResponseMessages.BusinessErrors.Validation062, AppResponseCodes.Messages.BusinessErrors.Validation062);
            }

            // Con la contraseña actual ya comprobada: la nueva tampoco puede ser una de las anteriores.
            if (await historialClaves.FueUsadaAsync(usuario, cambio.ClaveNueva, cancellationToken))
            {
                return ApiResponse<bool>.Invalid("claveNueva", AppResponseMessages.BusinessErrors.Validation141, AppResponseCodes.Messages.BusinessErrors.Validation141);
            }

            await historialClaves.ReemplazarAsync(usuario, cambio.ClaveNueva, ahora, cancellationToken);
            usuario.DebeCambiarClave = false;
            usuario.IntentosFallidos = 0;
            usuario.BloqueosConsecutivos = 0;
            usuario.UltimoIntentoFallido = null;
            usuario.BloqueadoHasta = null;
            usuario.HashTokenRecuperacionClave = null;
            usuario.TokenRecuperacionClaveExpira = null;
            await seguridad.InvalidarCodigosAsync(usuario.Id, PropositoCodigoVerificacion.RecuperacionClave, ahora, cancellationToken);
            await seguridad.InvalidarDesafiosAsync(usuario.Id, ahora, cancellationToken);

            // Cierra las sesiones de otros navegadores; la de este se mantiene.
            var actual = string.IsNullOrWhiteSpace(tokenRefresco) ? null : await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken);
            await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.CambioClave, actual?.UsuarioId == usuario.Id ? actual.Id : null, cancellationToken);
            await usuarios.GuardarCambiosAsync(cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);

        if (resultado.Status)
        {
            await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.ClaveCambiada, ahora, cancellationToken);
        }

        return resultado;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="u">Valor de entrada 'u'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static PerfilUsuario Mapear(Usuario u)
    {
        return new(u.IdPublico, u.Nombres, u.ApellidoPaterno, u.ApellidoMaterno, u.Correo, u.Telefono, u.CorreoConfirmado, u.CreadoEl, u.UltimoAcceso);
    }
}