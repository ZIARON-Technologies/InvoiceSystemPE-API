using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics;

namespace InvoiceSystemPE.Worker.Jobs;

/// <summary>
/// Medición de un ciclo de un trabajo del Worker: abre una actividad (seguimiento), registra la duración al terminar y,
/// si falla, deja un evento técnico con el tipo de error (nunca el mensaje, que puede traer datos del proveedor).
/// </summary>
public sealed class CicloTrabajo : IDisposable
{
    private readonly string trabajo;
    private readonly Activity actividad;
    private readonly long inicio = Stopwatch.GetTimestamp();
    private bool fallido;

    /// <summary>
    /// Crea la medición de un ciclo.
    /// </summary>
    /// <param name="trabajo">Nombre corto del trabajo.</param>
    private CicloTrabajo(string trabajo)
    {
        this.trabajo = trabajo;
        actividad = TelemetriaSistema.Actividades.StartActivity("worker." + trabajo + ".ciclo");
    }

    /// <summary>
    /// Empieza a medir un ciclo.
    /// </summary>
    /// <param name="trabajo">Nombre corto del trabajo (webhooks, gre, alertas, renovaciones, sunat).</param>
    /// <returns>La medición; se cierra con <c>using</c>.</returns>
    public static CicloTrabajo Iniciar(string trabajo)
    {
        return new CicloTrabajo(trabajo);
    }

    /// <summary>
    /// Marca el ciclo como fallido y deja el evento técnico (sin bloquear: si la cola está llena, se descarta).
    /// </summary>
    /// <param name="eventos">Registro de eventos técnicos.</param>
    /// <param name="error">Error del ciclo.</param>
    public void Fallo(IRegistroEventosTecnicos eventos, Exception error)
    {
        fallido = true;
        actividad?.SetStatus(ActivityStatusCode.Error);
        eventos.Registrar(new EventoTecnico
        {
            Fecha = DateTime.UtcNow,
            Origen = EventosTecnicos.OrigenWorker,
            Tipo = EventosTecnicos.TrabajoFallido,
            Ruta = trabajo,
            DuracionMs = (int)Math.Min(int.MaxValue, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds),
            Mensaje = error.GetType().Name,
            Correlacion = actividad?.TraceId.ToHexString()
        });
    }

    /// <summary>Registra la duración del ciclo y cierra la actividad.</summary>
    public void Dispose()
    {
        TelemetriaSistema.DuracionCicloTrabajo.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds, new KeyValuePair<string, object>("trabajo", trabajo), new KeyValuePair<string, object>("fallido", fallido));
        actividad?.Dispose();
    }
}