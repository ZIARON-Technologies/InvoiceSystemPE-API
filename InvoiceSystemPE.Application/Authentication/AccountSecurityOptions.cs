using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Opciones no sensibles de defensa ante intentos fallidos de inicio de sesión.</summary>
public sealed class AccountSecurityOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Section = "AccountSecurity";

    /// <summary>Errores consecutivos necesarios para aplicar un bloqueo.</summary>
    public int AttemptsBeforeLock { get; init; }

    /// <summary>Duración del primer bloqueo consecutivo.</summary>
    public int InitialLockMinutes { get; init; }

    /// <summary>Duración de los bloqueos repetidos antes del máximo.</summary>
    public int IntermediateLockMinutes { get; init; }

    /// <summary>Duración máxima de bloqueo ante ataques sostenidos.</summary>
    public int MaxLockMinutes { get; init; }

    /// <summary>Número de bloqueos consecutivos a partir del cual se usa la duración máxima.</summary>
    public int LocksBeforeMax { get; init; }

    /// <summary>Horas sin intentos fallidos tras las cuales se elimina la escalada acumulada.</summary>
    public int FailureFreeHoursToReset { get; init; }

    /// <summary>
    /// Minutos que dura la confirmación de contraseña para las acciones críticas (credenciales, accesos, API keys).
    /// No puede pasar de la duración del token de acceso, que es quien la lleva.
    /// </summary>
    public int ReauthenticationMinutes { get; init; } = 10;

    /// <summary>
    /// Días desde el último cambio de contraseña tras los cuales se le recuerda al usuario cambiarla (sin obligarlo).
    /// <c>0</c> desactiva el recordatorio.
    /// </summary>
    public int PasswordChangeReminderDays { get; init; } = 180;

    /// <summary>Indica si conviene recordarle al usuario cambiar su contraseña.</summary>
    /// <param name="lastChange">Último cambio de contraseña (o la creación de la cuenta), en UTC.</param>
    /// <param name="now">Fecha UTC actual.</param>
    /// <returns><c>true</c> si ya pasó el plazo y el recordatorio está activo.</returns>
    public bool RecommendPasswordChange(DateTime lastChange, DateTime now)
    {
        return PasswordChangeReminderDays > 0 && lastChange <= now.AddDays(-PasswordChangeReminderDays);
    }

    /// <summary>Comprueba que la política sea coherente y segura.</summary>
    public void Validate()
    {
        if (AttemptsBeforeLock is < 3 or > 10 || InitialLockMinutes < 1 || IntermediateLockMinutes < InitialLockMinutes
            || MaxLockMinutes < IntermediateLockMinutes || LocksBeforeMax < 2 || FailureFreeHoursToReset < 1
            || ReauthenticationMinutes is < 1 or > 15 || PasswordChangeReminderDays is < 0 or > 730)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message007);
        }
    }

    /// <summary>Obtiene la duración aplicable a un bloqueo consecutivo.</summary>
    public TimeSpan LockDuration(int consecutiveLocks)
    {
        var minutes = consecutiveLocks switch
        {
            <= 1 => InitialLockMinutes,
            _ when consecutiveLocks >= LocksBeforeMax => MaxLockMinutes,
            _ => IntermediateLockMinutes
        };

        return TimeSpan.FromMinutes(minutes);
    }
}