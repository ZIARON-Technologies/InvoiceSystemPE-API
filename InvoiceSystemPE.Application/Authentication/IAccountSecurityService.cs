using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Seguridad de la cuenta del usuario que inició sesión: verificación en dos pasos (TOTP) opcional, verificación del
/// celular (respaldo) y actividad reciente.
/// </summary>
public interface IAccountSecurityService
{
    /// <summary>Estado de la protección de la cuenta.</summary>
    Task<ApiResponse<SecurityStatus>> GetStatusAsync(Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Genera una clave nueva pendiente de confirmar y devuelve la URI para el QR.</summary>
    Task<ApiResponse<MfaSettings>> StartSettingsAsync(Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Activa MFA si el primer código es correcto y entrega los códigos de recuperación.</summary>
    Task<ApiResponse<GeneratedRecoveryCodes>> ConfirmSettingsAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza los códigos de recuperación (los anteriores dejan de servir). Pide un código vigente.</summary>
    Task<ApiResponse<GeneratedRecoveryCodes>> RegenerateCodesAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Desactiva MFA tras comprobar la contraseña y un código.</summary>
    Task<ApiResponse<bool>> DeactivateAsync(Guid userPublicId, RequestDeactivateMfa request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pide al proveedor enviar un código al celular del perfil por el canal elegido. 409 si no hay proveedor para ese
    /// canal o el celular ya está verificado; 400 si el perfil no tiene un celular válido.
    /// </summary>
    Task<ApiResponse<ResponseDestination>> SendPhoneCodeAsync(Guid userPublicId, PhoneCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Verifica el celular con el código recibido.</summary>
    Task<ApiResponse<bool>> VerifyPhoneAsync(Guid userPublicId, MfaCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Últimos eventos de seguridad de la cuenta (inicios de sesión, intentos fallidos, cambios).</summary>
    Task<ApiResponse<IReadOnlyList<SecurityEvent>>> ActivityAsync(Guid userPublicId, CancellationToken cancellationToken = default);
}