using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Opciones no sensibles de defensa ante intentos fallidos de inicio de sesión.</summary>
public sealed class OpcionesSeguridadCuenta
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "SeguridadCuenta";

    /// <summary>Errores consecutivos necesarios para aplicar un bloqueo.</summary>
    public int IntentosAntesDeBloquear { get; init; }

    /// <summary>Duración del primer bloqueo consecutivo.</summary>
    public int MinutosBloqueoInicial { get; init; }

    /// <summary>Duración de los bloqueos repetidos antes del máximo.</summary>
    public int MinutosBloqueoIntermedio { get; init; }

    /// <summary>Duración máxima de bloqueo ante ataques sostenidos.</summary>
    public int MinutosBloqueoMaximo { get; init; }

    /// <summary>Número de bloqueos consecutivos a partir del cual se usa la duración máxima.</summary>
    public int BloqueosAntesDeMaximo { get; init; }

    /// <summary>Horas sin intentos fallidos tras las cuales se elimina la escalada acumulada.</summary>
    public int HorasSinFallosParaReiniciar { get; init; }

    /// <summary>
    /// Minutos que dura la confirmación de contraseña para las acciones críticas (credenciales, accesos, API keys).
    /// No puede pasar de la duración del token de acceso, que es quien la lleva.
    /// </summary>
    public int MinutosReautenticacion { get; init; } = 10;

    /// <summary>
    /// Días desde el último cambio de contraseña tras los cuales se le recuerda al usuario cambiarla (sin obligarlo).
    /// <c>0</c> desactiva el recordatorio.
    /// </summary>
    public int DiasRecordatorioCambioClave { get; init; } = 180;

    /// <summary>Indica si conviene recordarle al usuario cambiar su contraseña.</summary>
    /// <param name="ultimoCambio">Último cambio de contraseña (o la creación de la cuenta), en UTC.</param>
    /// <param name="ahora">Fecha UTC actual.</param>
    /// <returns><c>true</c> si ya pasó el plazo y el recordatorio está activo.</returns>
    public bool RecomendarCambioClave(DateTime ultimoCambio, DateTime ahora)
    {
        return DiasRecordatorioCambioClave > 0 && ultimoCambio <= ahora.AddDays(-DiasRecordatorioCambioClave);
    }

    /// <summary>Comprueba que la política sea coherente y segura.</summary>
    public void Validar()
    {
        if (IntentosAntesDeBloquear is < 3 or > 10 || MinutosBloqueoInicial < 1 || MinutosBloqueoIntermedio < MinutosBloqueoInicial
            || MinutosBloqueoMaximo < MinutosBloqueoIntermedio || BloqueosAntesDeMaximo < 2 || HorasSinFallosParaReiniciar < 1
            || MinutosReautenticacion is < 1 or > 15 || DiasRecordatorioCambioClave is < 0 or > 730)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message007);
        }
    }

    /// <summary>Obtiene la duración aplicable a un bloqueo consecutivo.</summary>
    public TimeSpan DuracionBloqueo(int bloqueosConsecutivos)
    {
        var minutos = bloqueosConsecutivos switch
        {
            <= 1 => MinutosBloqueoInicial,
            _ when bloqueosConsecutivos >= BloqueosAntesDeMaximo => MinutosBloqueoMaximo,
            _ => MinutosBloqueoIntermedio
        };

        return TimeSpan.FromMinutes(minutos);
    }
}