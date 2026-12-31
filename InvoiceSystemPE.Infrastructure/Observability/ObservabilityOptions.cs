using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>Sección <c>Observabilidad</c>: límites del registro de eventos técnicos y umbral de solicitudes lentas.</summary>
public sealed class ObservabilityOptions
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Section = "Observability";

    /// <summary>Guarda los eventos técnicos en la base. Apagado, solo quedan el log y las métricas.</summary>
    public bool RegisterEvents { get; init; } = true;

    /// <summary>Eventos que caben en memoria esperando a guardarse; si se llena, los nuevos se descartan.</summary>
    public int QueueCapacity { get; init; } = 2000;

    /// <summary>Eventos que se guardan juntos en cada escritura.</summary>
    public int BatchSize { get; init; } = 100;

    /// <summary>Una solicitud que tarda más que esto (en milisegundos) se registra como lenta.</summary>
    public int SlowRequestThresholdMs { get; init; } = 3000;

    /// <summary>
    /// Comprueba que los valores estén en rangos razonables.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si algún valor no es válido.</exception>
    public void Validate()
    {
        if (QueueCapacity is < 10 or > 100_000 || BatchSize is < 1 or > 1000 || SlowRequestThresholdMs is < 100 or > 600_000)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message060);
        }
    }
}