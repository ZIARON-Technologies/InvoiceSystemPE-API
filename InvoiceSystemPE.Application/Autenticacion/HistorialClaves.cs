using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// No repetir contraseñas: la nueva no puede ser la actual ni una de las <see cref="ClavesAnterioresRecordadas"/>
/// anteriores. Se comparan con el mismo hash con sal de las contraseñas; nunca se guarda una contraseña en texto plano.
/// </summary>
/// <param name="usuarios">Repositorio de usuarios (contraseñas anteriores).</param>
/// <param name="hasher">Hash de contraseñas.</param>
public sealed class HistorialClaves(IRepositorioUsuarios usuarios, IHasherClave hasher) : IHistorialClaves
{
    /// <summary>Cuántas contraseñas anteriores, además de la actual, no se pueden volver a usar.</summary>
    public const int ClavesAnterioresRecordadas = 4;

    /// <summary>Indica si la contraseña ya fue usada: es la actual o una de las anteriores recordadas.</summary>
    /// <param name="usuario">Usuario que cambia su contraseña.</param>
    /// <param name="claveNueva">Contraseña elegida, en texto plano (no se guarda).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si ya la usó.</returns>
    public async Task<bool> FueUsadaAsync(Usuario usuario, string claveNueva, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(usuario.PasswordHash) && hasher.Verificar(usuario.PasswordHash, claveNueva))
        {
            return true;
        }

        var anteriores = await usuarios.ObtenerClavesAnterioresAsync(usuario.Id, ClavesAnterioresRecordadas, cancellationToken);
        return anteriores.Any(hash => hasher.Verificar(hash, claveNueva));
    }

    /// <summary>
    /// Guarda la contraseña actual entre las anteriores (solo su hash), pone la nueva y anota la fecha del cambio. Los
    /// cambios se guardan con el repositorio de usuarios.
    /// </summary>
    /// <param name="usuario">Usuario que cambia su contraseña.</param>
    /// <param name="claveNueva">Contraseña nueva, en texto plano (se guarda solo su hash).</param>
    /// <param name="ahora">Fecha UTC del cambio.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando el cambio queda listo para guardar.</returns>
    public async Task ReemplazarAsync(Usuario usuario, string claveNueva, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(usuario.PasswordHash))
        {
            var anterior = new ClaveAnterior { UsuarioId = usuario.Id, PasswordHash = usuario.PasswordHash, ReemplazadaEl = ahora };
            await usuarios.AgregarClaveAnteriorAsync(anterior, ClavesAnterioresRecordadas, cancellationToken);
        }

        usuario.PasswordHash = hasher.Generar(claveNueva);
        usuario.ClaveCambiadaEl = ahora;
    }
}