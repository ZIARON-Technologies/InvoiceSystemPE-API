using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Estado de la protección de la cuenta, para el centro de seguridad.</summary>
/// <param name="EmailConfirmed">El usuario confirmó su correo.</param>
/// <param name="AvailableEmail">Hay proveedor de correo: se pueden enviar enlaces y códigos.</param>
/// <param name="MfaEnabled">El inicio de sesión pide un código de la aplicación autenticadora.</param>
/// <param name="AvailableRecoveryCodes">Códigos de recuperación sin usar (0 si MFA está apagado).</param>
/// <param name="RegisteredPhone">Tiene un teléfono en su perfil.</param>
/// <param name="PhoneVerified">El teléfono se verificó con un código.</param>
/// <param name="MaskedPhone">El teléfono con solo sus últimos dígitos visibles (por ejemplo, ••• ••• 321).</param>
/// <param name="PhoneChannels">Canales con proveedor para verificar el teléfono (vacío si no hay ninguno).</param>
public sealed record SecurityStatus(
    bool EmailConfirmed,
    bool AvailableEmail,
    bool MfaEnabled,
    int AvailableRecoveryCodes,
    bool RegisteredPhone,
    bool PhoneVerified,
    string MaskedPhone,
    IReadOnlyList<VerificationChannel> PhoneChannels);