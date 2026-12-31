using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// No repetir contraseñas: la nueva no puede ser la actual ni una de las <see cref="RememberedPreviousPasswords"/>
/// anteriores. Se comparan con el mismo hash con sal de las contraseñas; nunca se guarda una contraseña en texto plano.
/// </summary>
/// <param name="userRepository">Repositorio de usuarios (contraseñas anteriores).</param>
/// <param name="hasher">Hash de contraseñas.</param>
public sealed class PasswordHistoryService(IUserRepository userRepository, IPasswordHasher hasher) : IPasswordHistoryService
{
    /// <summary>Cuántas contraseñas anteriores, además de la actual, no se pueden volver a usar.</summary>
    public const int RememberedPreviousPasswords = 4;

    /// <summary>Indica si la contraseña ya fue usada: es la actual o una de las anteriores recordadas.</summary>
    /// <param name="user">Usuario que cambia su contraseña.</param>
    /// <param name="newPassword">Contraseña elegida, en texto plano (no se guarda).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si ya la usó.</returns>
    public async Task<bool> WasUsedAsync(AppUser user, string newPassword, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(user.PasswordHash) && hasher.Verify(user.PasswordHash, newPassword))
        {
            return true;
        }

        var previous = await userRepository.GetPreviousPasswordsAsync(user.Id, RememberedPreviousPasswords, cancellationToken);
        return previous.Any(hash => hasher.Verify(hash, newPassword));
    }

    /// <summary>
    /// Guarda la contraseña actual entre las anteriores (solo su hash), pone la nueva y anota la fecha del cambio. Los
    /// cambios se guardan con el repositorio de usuarios.
    /// </summary>
    /// <param name="user">Usuario que cambia su contraseña.</param>
    /// <param name="newPassword">Contraseña nueva, en texto plano (se guarda solo su hash).</param>
    /// <param name="now">Fecha UTC del cambio.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando el cambio queda listo para guardar.</returns>
    public async Task ReplaceAsync(AppUser user, string newPassword, DateTime now, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(user.PasswordHash))
        {
            var previous = new PasswordHistory { UserId = user.Id, PasswordHash = user.PasswordHash, ReplacedAt = now };
            await userRepository.AddPasswordHistoryAsync(previous, RememberedPreviousPasswords, cancellationToken);
        }

        user.PasswordHash = hasher.Generate(newPassword);
        user.PasswordChangedAt = now;
    }
}