using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Contrato para no repetir contraseñas: al cambiarla (desde el perfil, con enlace o con código de recuperación) la
/// nueva no puede ser la actual ni una de las anteriores que se recuerdan.
/// </summary>
public interface IHistorialClaves
{
    /// <summary>Indica si la contraseña ya fue usada: es la actual o una de las anteriores recordadas.</summary>
    /// <param name="usuario">Usuario que cambia su contraseña.</param>
    /// <param name="claveNueva">Contraseña elegida, en texto plano (no se guarda).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si ya la usó.</returns>
    Task<bool> FueUsadaAsync(Usuario usuario, string claveNueva, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la contraseña actual entre las anteriores (solo su hash), pone la nueva y anota la fecha del cambio. Los
    /// cambios se guardan con el repositorio de usuarios.
    /// </summary>
    /// <param name="usuario">Usuario que cambia su contraseña.</param>
    /// <param name="claveNueva">Contraseña nueva, en texto plano (se guarda solo su hash).</param>
    /// <param name="ahora">Fecha UTC del cambio.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando el cambio queda listo para guardar.</returns>
    Task ReemplazarAsync(Usuario usuario, string claveNueva, DateTime ahora, CancellationToken cancellationToken = default);
}