using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace InvoiceSystemPE.Common.Observability;

/// <summary>
/// Fuentes de telemetría independientes del proveedor. No exportan información por sí mismas.
/// </summary>
public static class SystemTelemetry
{
    /// <summary>Nombre estable para configurar los recolectores de trazas y métricas.</summary>
    public const string Name = "InvoiceSystemPE";

    /// <summary>Fuente para relacionar operaciones instrumentadas.</summary>
    public static readonly ActivitySource Activities = new(Name);

    /// <summary>Fuente para métricas operativas de baja cardinalidad.</summary>
    public static readonly Meter Meter = new(Name);

    /// <summary>Duración de cada ciclo de procesamiento del worker SUNAT, en milisegundos.</summary>
    public static readonly Histogram<double> SunatCycleDuration = Meter.CreateHistogram<double>("invoicesystem.worker.sunat.cycle.duration", "ms");

    /// <summary>Duración de cada ciclo de un trabajo del Worker (etiqueta <c>trabajo</c>), en milisegundos.</summary>
    public static readonly Histogram<double> WorkCycleDuration = Meter.CreateHistogram<double>("invoicesystem.worker.cycle.duration", "ms");

    /// <summary>Duración de las solicitudes HTTP (etiquetas: método, ruta como plantilla y código), en milisegundos.</summary>
    public static readonly Histogram<double> RequestDuration = Meter.CreateHistogram<double>("invoicesystem.api.request.duration", "ms");

    /// <summary>Notificaciones de pasarelas procesadas (etiquetas: pasarela y resultado, sin datos del pago).</summary>
    public static readonly Counter<long> PaymentNotifications = Meter.CreateCounter<long>("invoicesystem.payments.notifications");

    /// <summary>Eventos técnicos descartados porque la cola estaba llena o la base de datos no respondió.</summary>
    public static readonly Counter<long> DiscardedTechnicalEvents = Meter.CreateCounter<long>("invoicesystem.technical-events.discarded");
}