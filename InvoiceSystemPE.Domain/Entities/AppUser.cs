namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Persona que entra al panel. Puede trabajar en varias empresas con un rol distinto en cada una.
/// </summary>
public class AppUser : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Names { get; set; }

    /// <summary>
    /// Apellido paterno.
    /// </summary>
    public string PaternalSurname { get; set; }

    /// <summary>
    /// Apellido materno.
    /// </summary>
    public string MaternalSurname { get; set; }

    /// <summary>
    /// Nombres y apellidos para mostrar (no se guarda en la base de datos).
    /// </summary>
    public string FullName => $"{Names} {PaternalSurname} {MaternalSurname}";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// Idioma que eligió para la aplicación y los correos (BCP 47, por defecto <c>es-PE</c>).
    /// </summary>
    public string LanguageCode { get; set; } = "es-PE";

    /// <summary>
    /// Hash con sal; nunca la contraseña.
    /// </summary>
    public string PasswordHash { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool EmailConfirmed { get; set; }

    /// <summary>Hash del enlace vigente para confirmar el correo; nunca se persiste el enlace original.</summary>
    public string EmailConfirmationTokenHash { get; set; }

    /// <summary>Vencimiento UTC del enlace de confirmación.</summary>
    public DateTime? EmailConfirmationTokenExpiresAt { get; set; }

    /// <summary>Hash del enlace vigente para restablecer la contraseña; nunca se persiste el enlace original.</summary>
    public string PasswordRecoveryTokenHash { get; set; }

    /// <summary>Vencimiento UTC del enlace de recuperación.</summary>
    public DateTime? PasswordRecoveryTokenExpiresAt { get; set; }

    /// <summary>
    /// La contraseña es temporal (la puso un administrador): debe cambiarla al entrar.
    /// </summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Fecha UTC del último cambio de contraseña; <c>null</c> si nunca la cambió (se toma la fecha de creación). Sirve
    /// para recordarle cambiarla cada cierto tiempo, sin obligarlo.
    /// </summary>
    public DateTime? PasswordChangedAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int FailedAttempts { get; set; }

    /// <summary>Bloqueos consecutivos dentro de la ventana de seguridad; determina la duración escalonada.</summary>
    public int ConsecutiveLocks { get; set; }

    /// <summary>Fecha UTC del último error de inicio de sesión para reiniciar la escalada tras un período limpio.</summary>
    public DateTime? LastFailedAttemptAt { get; set; }

    /// <summary>
    /// El celular se verificó con un código (mensaje, llamada o WhatsApp, según el proveedor). Sirve solo como
    /// respaldo de acceso, nunca como único segundo factor. Cambiar el teléfono lo vuelve a <see langword="false"/>.
    /// </summary>
    public bool PhoneVerified { get; set; }

    /// <summary>Inicio de la ventana de una hora con la que se cuentan los correos de enlace o código pedidos.</summary>
    public DateTime? EmailSubmissionsSince { get; set; }

    /// <summary>Correos de enlace o código pedidos dentro de la ventana actual (límite por cuenta).</summary>
    public int EmailSubmissions { get; set; }

    /// <summary>Indica si el usuario debe superar un segundo factor al iniciar sesión.</summary>
    public bool MfaEnabled { get; set; }

    /// <summary>Semilla TOTP cifrada; solo existe después de confirmar la configuración MFA.</summary>
    public string ProtectedTotpSecret { get; set; }

    /// <summary>Semilla TOTP temporal cifrada mientras el usuario confirma su configuración.</summary>
    public string ProtectedPendingTotpSecret { get; set; }

    /// <summary>Vencimiento UTC de la configuración TOTP que aún no fue confirmada.</summary>
    public DateTime? PendingTotpExpiresAt { get; set; }

    /// <summary>Último intervalo TOTP aceptado para evitar reutilizar un código dentro de su ventana.</summary>
    public long? LastAcceptedTotpInterval { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? BlockedUntil { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? LastAccess { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<AccountUser> Accounts { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<CompanyUser> Companies { get; set; } = [];

    /// <summary>Códigos de recuperación entregados al activar MFA.</summary>
    public ICollection<MfaRecoveryCode> MfaRecoveryCodes { get; set; } = [];

    /// <summary>Desafíos MFA pendientes, vencidos o consumidos de este usuario.</summary>
    public ICollection<MfaChallenge> MfaChallenges { get; set; } = [];

    /// <summary>Códigos de un solo uso enviados al usuario (recuperación por correo y, a futuro, SMS).</summary>
    public ICollection<VerificationCode> VerificationCodes { get; set; } = [];

    /// <summary>Contraseñas que ya usó (solo hash), para no repetirlas.</summary>
    public ICollection<PasswordHistory> PreviousPasswords { get; set; } = [];
}