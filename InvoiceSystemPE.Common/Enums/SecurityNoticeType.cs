namespace InvoiceSystemPE.Common.Enums;

/// <summary>Cambio de seguridad de la cuenta que se avisa por correo y se registra en la actividad.</summary>
public enum SecurityNoticeType : byte
{
    /// <summary>Se activó la verificación en dos pasos.</summary>
    ActivatedStepTwoVerification = 1,

    /// <summary>Se desactivó la verificación en dos pasos.</summary>
    DeactivatedStepTwoVerification = 2,

    /// <summary>Se generaron códigos de recuperación nuevos.</summary>
    NewRecoveryCodes = 3,

    /// <summary>Se cambió la contraseña (desde la cuenta o al recuperarla).</summary>
    CredentialChanged = 4,

    /// <summary>La cuenta se bloqueó por intentos fallidos.</summary>
    BlockedAccount = 5,

    /// <summary>Se inició sesión desde un navegador o equipo que no se había usado antes.</summary>
    SessionNewStart = 6,

    /// <summary>Se verificó el celular.</summary>
    PhoneVerified = 7,

    /// <summary>Un administrador o soporte restableció el acceso (contraseña temporal nueva).</summary>
    ResetAccess = 8,

    /// <summary>Se confirmó el correo de la cuenta.</summary>
    EmailConfirmed = 9
}