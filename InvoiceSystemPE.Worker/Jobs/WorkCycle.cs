using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Medición de un ciclo de un trabajo del Worker: abre una actividad (seguimiento), registra la duración al terminar y,
/// si falla, deja un evento técnico con el tipo de error (nunca el mensaje, que puede traer datos del proveedor).
/// </summary>
public sealed class WorkCycle : IDisposable
{
    private readonly string work;
    private readonly Activity activity;
    private readonly long start = Stopwatch.GetTimestamp();
    private bool failed;

    /// <summary>
    /// Crea la medición de un ciclo.
    /// </summary>
    /// <param name="work">Nombre corto del trabajo.</param>
    private WorkCycle(string work)
    {
        this.work = work;
        activity = SystemTelemetry.Activities.StartActivity("worker." + work + ".cycle");
    }

    /// <summary>
    /// Empieza a medir un ciclo.
    /// </summary>
    /// <param name="work">Nombre corto del trabajo (webhooks, gre, alertas, renovaciones, sunat).</param>
    /// <returns>La medición; se cierra con <c>using</c>.</returns>
    public static WorkCycle Start(string work)
    {
        return new WorkCycle(work);
    }

    /// <summary>
    /// Marca el ciclo como fallido y deja el evento técnico (sin bloquear: si la cola está llena, se descarta).
    /// </summary>
    /// <param name="events">Registro de eventos técnicos.</param>
    /// <param name="error">Error del ciclo.</param>
    public void Failure(ITechnicalEventLog events, Exception error)
    {
        failed = true;
        activity?.SetStatus(ActivityStatusCode.Error);
        events.Register(new TechnicalEvent
        {
            Date = DateTime.UtcNow,
            Source = TechnicalEvents.WorkerSource,
            Type = TechnicalEvents.FailedWork,
            Path = work,
            DurationMs = (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(start).TotalMilliseconds),
            Message = error.GetType().Name,
            Correlation = activity?.TraceId.ToHexString()
        });
    }

    /// <summary>Registra la duración del ciclo y cierra la actividad.</summary>
    public void Dispose()
    {
        SystemTelemetry.WorkCycleDuration.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, new KeyValuePair<string, object>("work", work), new KeyValuePair<string, object>("failed", failed));
        activity?.Dispose();
    }
}