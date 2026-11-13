using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.MiPerfil;

public sealed record DatosPerfil(string? Nombres, string? Apellidos, string? Telefono);

public sealed record CambioClave(string? ClaveActual, string? ClaveNueva);

public sealed record PerfilUsuario(
    Guid IdPublico,
    string Nombres,
    string Apellidos,
    string Correo,
    string? Telefono,
    bool CorreoConfirmado,
    DateTime CreadoEl,
    DateTime? UltimoAcceso);

/// <summary>
/// "Mi perfil": datos de la persona que usa el sistema y cambio de contraseña. Los datos que van en los
/// comprobantes son de la empresa y del cliente, no del usuario: por eso aquí no se pide DNI ni dirección.
/// </summary>
public interface IMiPerfilService
{
    Task<Resultado<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    Task<Resultado<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default);

    /// <summary>Cambia la contraseña y cierra las demás sesiones (se mantiene la de este navegador).</summary>
    Task<Resultado<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string? tokenRefresco, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class MiPerfilService(IRepositorioUsuarios usuarios, IHasherClave hasher, TimeProvider reloj) : IMiPerfilService
{
    private const string NoEncontrado = "No encontramos tu usuario. Vuelve a iniciar sesión.";

    public async Task<Resultado<PerfilUsuario>> ObtenerAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        return usuario is null ? Resultado<PerfilUsuario>.NoEncontrado(NoEncontrado) : Resultado<PerfilUsuario>.Ok(Mapear(usuario));
    }

    public async Task<Resultado<PerfilUsuario>> ActualizarAsync(Guid usuarioIdPublico, DatosPerfil datos, CancellationToken cancellationToken = default)
    {
        var nombres = Texto.Limpiar(datos.Nombres);
        var apellidos = Texto.Limpiar(datos.Apellidos);
        var telefono = Texto.Limpiar(datos.Telefono);

        var errores = new Dictionary<string, string>();
        if (nombres is null)
        {
            errores["nombres"] = "Escribe tus nombres.";
        }
        else if (nombres.Length > ReglasCuenta.NombreMaximo)
        {
            errores["nombres"] = $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
        }

        if (apellidos is null)
        {
            errores["apellidos"] = "Escribe tus apellidos.";
        }
        else if (apellidos.Length > ReglasCuenta.NombreMaximo)
        {
            errores["apellidos"] = $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
        }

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

        usuario.Nombres = nombres!;
        usuario.Apellidos = apellidos!;
        usuario.Telefono = telefono;
        await usuarios.GuardarCambiosAsync(cancellationToken);
        return Resultado<PerfilUsuario>.Ok(Mapear(usuario));
    }

    public async Task<Resultado<bool>> CambiarClaveAsync(Guid usuarioIdPublico, CambioClave cambio, string? tokenRefresco, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return Resultado<bool>.NoEncontrado(NoEncontrado);
        }

        if (!hasher.Verificar(usuario.PasswordHash, cambio.ClaveActual ?? string.Empty))
        {
            return Resultado<bool>.Invalido("claveActual", "La contraseña actual no es correcta.");
        }

        if (ReglasCuenta.ValidarClave(cambio.ClaveNueva) is { } error)
        {
            return Resultado<bool>.Invalido("claveNueva", error);
        }

        if (cambio.ClaveNueva == cambio.ClaveActual)
        {
            return Resultado<bool>.Invalido("claveNueva", "La contraseña nueva debe ser distinta de la actual.");
        }

        usuario.PasswordHash = hasher.Generar(cambio.ClaveNueva!);
        usuario.DebeCambiarClave = false;
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;

        // Cierra las sesiones de otros navegadores; la de este se mantiene.
        var actual = string.IsNullOrWhiteSpace(tokenRefresco) ? null : await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken);
        await usuarios.RevocarTokensAsync(usuario.Id, reloj.GetUtcNow().UtcDateTime, MotivoRevocacion.CambioClave, actual?.UsuarioId == usuario.Id ? actual.Id : null, cancellationToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);
        return Resultado<bool>.Ok(true);
    }

    private static PerfilUsuario Mapear(Usuario u) =>
        new(u.IdPublico, u.Nombres, u.Apellidos, u.Correo, u.Telefono, u.CorreoConfirmado, u.CreadoEl, u.UltimoAcceso);
}