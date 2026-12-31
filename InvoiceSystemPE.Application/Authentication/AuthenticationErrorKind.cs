namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Motivo por el que falla un registro o un inicio de sesión.
/// </summary>
public enum AuthenticationErrorKind
{
    /// <summary>
    /// Datos que no cumplen las reglas (detalle en los errores por campo).
    /// </summary>
    InvalidData = 1,
    /// <summary>Ya existe una cuenta con ese correo.</summary>
    RegisteredEmail,
    /// <summary>Correo o contraseña incorrectos.</summary>
    InvalidCredentials,
    /// <summary>
    /// Demasiados intentos fallidos: bloqueada por unos minutos.
    /// </summary>
    BlockedAccount,
    /// <summary>El correo todavía no fue confirmado.</summary>
    EmailWithoutConfirm,
    /// <summary>La cuenta o el usuario están desactivados.</summary>
    InactiveAccount,
    /// <summary>
    /// Token de refresco inexistente, vencido o revocado: hay que volver a iniciar sesión.
    /// </summary>
    InvalidSession,
    /// <summary>
    /// La sesión se cerró porque el usuario inició sesión en otro navegador o dispositivo.
    /// </summary>
    ReplacedSession,

    /// <summary>El código del segundo factor no es correcto.</summary>
    InvalidSecondFactor,

    /// <summary>El desafío MFA no existe, venció, ya se usó o agotó sus intentos.</summary>
    ExpiredChallenge,

    /// <summary>No se puede enviar un código al celular de respaldo (sin celular verificado o sin proveedor).</summary>
    AvailableNotBackup,
    /// <summary>El usuario no tiene acceso a la empresa pedida.</summary>
    AllowedNotCompany
}