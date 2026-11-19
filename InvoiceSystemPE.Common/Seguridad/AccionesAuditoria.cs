namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>
/// Códigos de acción de la auditoría. Los de seguridad de la cuenta empiezan con <see cref="PrefijoCuenta"/> y se
/// muestran a su dueño en "Actividad reciente".
/// </summary>
public static class AccionesAuditoria
{
    /// <summary>Prefijo de los eventos de seguridad de una cuenta de usuario.</summary>
    public const string PrefijoCuenta = "cuenta.";

    /// <summary>Inicio de sesión correcto.</summary>
    public const string SesionIniciada = "cuenta.sesion-iniciada";

    /// <summary>Inicio de sesión desde un navegador o equipo nuevo.</summary>
    public const string SesionNuevoEquipo = "cuenta.sesion-nuevo-equipo";

    /// <summary>Contraseña o código incorrecto al iniciar sesión.</summary>
    public const string IntentoFallido = "cuenta.intento-fallido";

    /// <summary>Cuenta bloqueada por intentos fallidos.</summary>
    public const string CuentaBloqueada = "cuenta.bloqueada";

    /// <summary>Contraseña cambiada (por el usuario o al recuperarla).</summary>
    public const string ClaveCambiada = "cuenta.clave-cambiada";

    /// <summary>Correo confirmado.</summary>
    public const string CorreoConfirmado = "cuenta.correo-confirmado";

    /// <summary>Verificación en dos pasos activada.</summary>
    public const string VerificacionActivada = "cuenta.verificacion-activada";

    /// <summary>Verificación en dos pasos desactivada.</summary>
    public const string VerificacionDesactivada = "cuenta.verificacion-desactivada";

    /// <summary>Códigos de recuperación nuevos.</summary>
    public const string CodigosNuevos = "cuenta.codigos-nuevos";

    /// <summary>Contraseña confirmada para una acción crítica.</summary>
    public const string Reautenticacion = "cuenta.reautenticacion";

    /// <summary>Celular verificado.</summary>
    public const string TelefonoVerificado = "cuenta.telefono-verificado";

    /// <summary>Acceso restablecido por un administrador o por soporte.</summary>
    public const string AccesoRestablecido = "cuenta.acceso-restablecido";

    /// <summary>Un administrador quitó el acceso de un usuario a una empresa.</summary>
    public const string AccesoEmpresaRetirado = "empresa.acceso-retirado";

    /// <summary>Un administrador restableció el acceso de un usuario (registro del lado de la empresa).</summary>
    public const string AccesoEmpresaRestablecido = "empresa.acceso-restablecido";
}