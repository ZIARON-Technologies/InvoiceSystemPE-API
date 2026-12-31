using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Opciones no sensibles del flujo de correo (sección <c>Correo</c>).</summary>
public sealed class EmailOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Section = "Email";

    /// <summary>Exige confirmar la dirección antes de iniciar sesión.</summary>
    public bool RequiresConfirmation { get; init; }

    /// <summary>Duración de los enlaces de confirmación de correo y de invitación a un usuario nuevo.</summary>
    public int TokenValidityMinutes { get; init; } = 60;

    /// <summary>
    /// Duración del enlace para recuperar la contraseña. Es corta porque da acceso a la cuenta; además el enlace deja de
    /// servir al cambiar la contraseña, al pedir otro enlace, o al cambiarla desde el perfil.
    /// </summary>
    public int RecoveryValidityMinutes { get; init; } = 15;

    /// <summary>Duración del código corto de recuperación enviado por correo.</summary>
    public int CodeValidityMinutes { get; init; } = 15;

    /// <summary>Intentos que admite un código corto antes de anularse.</summary>
    public int CodeAttempts { get; init; } = 5;

    /// <summary>
    /// Máximo de correos de enlace o código que una misma cuenta puede pedir por hora (además del límite por IP). Al
    /// pasarlo, la respuesta sigue siendo la misma pero no se envía nada.
    /// </summary>
    public int SubmissionsPerHour { get; init; } = 5;

    /// <summary>Comprueba que las vigencias y los intentos estén en rangos seguros.</summary>
    public void Validate()
    {
        if (TokenValidityMinutes is < 5 or > 1440 || RecoveryValidityMinutes is < 5 or > 60)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message003);
        }

        if (CodeValidityMinutes is < 5 or > 60 || CodeAttempts is < 3 or > 10)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message004);
        }

        if (SubmissionsPerHour is < 2 or > 20)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message005);
        }
    }
}