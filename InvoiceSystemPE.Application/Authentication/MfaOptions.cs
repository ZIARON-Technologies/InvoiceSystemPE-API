using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Opciones no sensibles del segundo factor TOTP (sección <c>Mfa</c>).</summary>
public sealed class MfaOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Section = "Mfa";

    /// <summary>Nombre con el que la cuenta aparece en la aplicación autenticadora (parámetro <c>issuer</c>).</summary>
    public string Issuer { get; init; }

    /// <summary>Minutos que tiene el usuario para escribir el código después de la contraseña.</summary>
    public int ChallengeMinutes { get; init; }

    /// <summary>Códigos incorrectos que admite un desafío antes de anularse.</summary>
    public int ChallengeAttempts { get; init; }

    /// <summary>Minutos para escanear el QR y confirmar el primer código.</summary>
    public int SettingsMinutes { get; init; }

    /// <summary>Cantidad de códigos de recuperación que se entregan al activar MFA.</summary>
    public int RecoveryCodeCount { get; init; }

    /// <summary>Comprueba que la configuración sea coherente y segura.</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || Issuer.Contains(':') || ChallengeMinutes is < 1 or > 15 || ChallengeAttempts is < 3 or > 10
            || SettingsMinutes is < 5 or > 60 || RecoveryCodeCount is < 5 or > 20)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message006);
        }
    }
}