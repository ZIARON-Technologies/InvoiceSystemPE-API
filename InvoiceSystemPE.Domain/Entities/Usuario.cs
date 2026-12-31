namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Persona que entra al panel. Puede trabajar en varias empresas con un rol distinto en cada una.
/// </summary>
public class Usuario : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Correo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombres { get; set; }

    /// <summary>
    /// Apellido paterno.
    /// </summary>
    public string ApellidoPaterno { get; set; }

    /// <summary>
    /// Apellido materno.
    /// </summary>
    public string ApellidoMaterno { get; set; }

    /// <summary>
    /// Nombres y apellidos para mostrar (no se guarda en la base de datos).
    /// </summary>
    public string NombreCompleto => $"{Nombres} {ApellidoPaterno} {ApellidoMaterno}";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Telefono { get; set; }

    /// <summary>
    /// Hash con sal; nunca la contraseña.
    /// </summary>
    public string PasswordHash { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool CorreoConfirmado { get; set; }

    /// <summary>Hash del enlace vigente para confirmar el correo; nunca se persiste el enlace original.</summary>
    public string HashTokenConfirmacionCorreo { get; set; }

    /// <summary>Vencimiento UTC del enlace de confirmación.</summary>
    public DateTime? TokenConfirmacionCorreoExpira { get; set; }

    /// <summary>Hash del enlace vigente para restablecer la contraseña; nunca se persiste el enlace original.</summary>
    public string HashTokenRecuperacionClave { get; set; }

    /// <summary>Vencimiento UTC del enlace de recuperación.</summary>
    public DateTime? TokenRecuperacionClaveExpira { get; set; }

    /// <summary>
    /// La contraseña es temporal (la puso un administrador): debe cambiarla al entrar.
    /// </summary>
    public bool DebeCambiarClave { get; set; }

    /// <summary>
    /// Fecha UTC del último cambio de contraseña; <c>null</c> si nunca la cambió (se toma la fecha de creación). Sirve
    /// para recordarle cambiarla cada cierto tiempo, sin obligarlo.
    /// </summary>
    public DateTime? ClaveCambiadaEl { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int IntentosFallidos { get; set; }

    /// <summary>Bloqueos consecutivos dentro de la ventana de seguridad; determina la duración escalonada.</summary>
    public int BloqueosConsecutivos { get; set; }

    /// <summary>Fecha UTC del último error de inicio de sesión para reiniciar la escalada tras un período limpio.</summary>
    public DateTime? UltimoIntentoFallido { get; set; }

    /// <summary>
    /// El celular se verificó con un código (mensaje, llamada o WhatsApp, según el proveedor). Sirve solo como
    /// respaldo de acceso, nunca como único segundo factor. Cambiar el teléfono lo vuelve a <see langword="false"/>.
    /// </summary>
    public bool TelefonoVerificado { get; set; }

    /// <summary>Inicio de la ventana de una hora con la que se cuentan los correos de enlace o código pedidos.</summary>
    public DateTime? EnviosCorreoDesde { get; set; }

    /// <summary>Correos de enlace o código pedidos dentro de la ventana actual (límite por cuenta).</summary>
    public int EnviosCorreo { get; set; }

    /// <summary>Indica si el usuario debe superar un segundo factor al iniciar sesión.</summary>
    public bool MfaHabilitado { get; set; }

    /// <summary>Semilla TOTP cifrada; solo existe después de confirmar la configuración MFA.</summary>
    public string SecretoTotpProtegido { get; set; }

    /// <summary>Semilla TOTP temporal cifrada mientras el usuario confirma su configuración.</summary>
    public string SecretoTotpPendienteProtegido { get; set; }

    /// <summary>Vencimiento UTC de la configuración TOTP que aún no fue confirmada.</summary>
    public DateTime? TotpPendienteExpira { get; set; }

    /// <summary>Último intervalo TOTP aceptado para evitar reutilizar un código dentro de su ventana.</summary>
    public long? UltimoIntervaloTotpAceptado { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? BloqueadoHasta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? UltimoAcceso { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<CuentaUsuario> Cuentas { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<EmpresaUsuario> Empresas { get; set; } = [];

    /// <summary>Códigos de recuperación entregados al activar MFA.</summary>
    public ICollection<CodigoRecuperacionMfa> CodigosRecuperacionMfa { get; set; } = [];

    /// <summary>Desafíos MFA pendientes, vencidos o consumidos de este usuario.</summary>
    public ICollection<DesafioMfa> DesafiosMfa { get; set; } = [];

    /// <summary>Códigos de un solo uso enviados al usuario (recuperación por correo y, a futuro, SMS).</summary>
    public ICollection<CodigoVerificacion> CodigosVerificacion { get; set; } = [];

    /// <summary>Contraseñas que ya usó (solo hash), para no repetirlas.</summary>
    public ICollection<ClaveAnterior> ClavesAnteriores { get; set; } = [];
}