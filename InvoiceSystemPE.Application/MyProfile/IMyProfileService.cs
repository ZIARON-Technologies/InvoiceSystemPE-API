using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.MyProfile;

/// <summary>
/// "Mi perfil": datos de la persona que usa el sistema y cambio de contraseña. Los datos que van en los
/// comprobantes son de la empresa y del cliente, no del usuario: por eso aquí no se pide DNI ni dirección.
/// </summary>
public interface IMyProfileService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<UserProfile>> GetAsync(Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<UserProfile>> UpdateAsync(Guid userPublicId, ProfileData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia la contraseña y cierra las demás sesiones (se mantiene la de este navegador).
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="change">Valor de entrada 'change'.</param>
    /// <param name="refreshToken">Valor de entrada 'refreshToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> ChangePasswordAsync(Guid userPublicId, PasswordChange change, string refreshToken, CancellationToken cancellationToken = default);
}