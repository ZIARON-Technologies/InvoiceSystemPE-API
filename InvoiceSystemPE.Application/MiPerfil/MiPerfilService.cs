using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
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
    Task<Resultado<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia la contraseña y cierra las demás sesiones (se mantiene la de este navegador).
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cambio">Valor de entrada 'cambio'.</param>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string tokenRefresco, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class MiPerfilService(IRepositorioUsuarios usuarios, IRepositorioSeguridadCuenta seguridad, IHasherClave hasher, IAvisosSeguridad avisos, TimeProvider reloj) : IMiPerfilService
{

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>
    private const string NoEncontrado = "No encontramos tu usuario. Vuelve a iniciar sesión.";

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);

        return usuario is null ? Resultado<PerfilUsuario>.NoEncontrado(NoEncontrado) : Resultado<PerfilUsuario>.Ok(Mapear(usuario));
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default)
    {
        var nombres = Texto.Limpiar(datos.Nombres);
        var apellidoPaterno = Texto.Limpiar(datos.ApellidoPaterno);
        var apellidoMaterno = Texto.Limpiar(datos.ApellidoMaterno);
        var telefono = Texto.Limpiar(datos.Telefono);

        var errores = new Dictionary<string, string>();
        if (nombres is null)
        {
            errores["nombres"] = "Escribe tus nombres.";
        }
        else
        {
            if (nombres.Length > ReglasCuenta.NombreMaximo)
            {
                errores["nombres"] = $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
            }
        }
        ReglasCuenta.ValidarApellidos(errores, apellidoPaterno, apellidoMaterno, "tu");
        if (telefono is not null && !Texto.EsTelefonoValido(telefono))
        {
            errores["telefono"] = "Escribe solo números (puede empezar con +). Ejemplo: 987 654 321";
        }

        if (errores.Count > 0)
        {
            return Resultado<PerfilUsuario>.Invalido(errores);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return Resultado<PerfilUsuario>.NoEncontrado(NoEncontrado);
        }

        usuario.Nombres = nombres;
        usuario.ApellidoPaterno = apellidoPaterno;
        usuario.ApellidoMaterno = apellidoMaterno;
        if (!string.Equals(Telefonos.AE164(usuario.Telefono), Telefonos.AE164(telefono), StringComparison.Ordinal))
        {
            // Un celular distinto hay que volver a verificarlo.
            usuario.TelefonoVerificado = false;
        }

        usuario.Telefono = telefono;
        await usuarios.GuardarCambiosAsync(cancellationToken);

        return Resultado<PerfilUsuario>.Ok(Mapear(usuario));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cambio">Valor de entrada 'cambio'.</param>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string tokenRefresco, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return Resultado<bool>.NoEncontrado(NoEncontrado);
        }

        if (ReglasCuenta.ValidarClave(cambio.ClaveNueva) is { } error)
        {
            return Resultado<bool>.Invalido("claveNueva", error);
        }

        if (cambio.ClaveNueva == cambio.ClaveActual)
        {
            return Resultado<bool>.Invalido("claveNueva", "La contraseña nueva debe ser distinta de la actual.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo || !hasher.Verificar(usuario.PasswordHash, cambio.ClaveActual ?? string.Empty))
            {
                return Resultado<bool>.Invalido("claveActual", "La contraseña actual no es correcta.");
            }

            usuario.PasswordHash = hasher.Generar(cambio.ClaveNueva);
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

            return Resultado<bool>.Ok(true);
        }, cancellationToken);

        if (resultado.Exito)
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