using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace InvoiceSystemPE.Common.Observabilidad;

/// <summary>
/// Fuentes de telemetría independientes del proveedor. No exportan información por sí mismas.
/// </summary>
public static class TelemetriaSistema
{
    /// <summary>Nombre estable para configurar los recolectores de trazas y métricas.</summary>
    public const string Nombre = "InvoiceSystemPE";

    /// <summary>Fuente para relacionar operaciones instrumentadas.</summary>
    public static readonly ActivitySource Actividades = new(Nombre);

    /// <summary>Fuente para métricas operativas de baja cardinalidad.</summary>
    public static readonly Meter Medidor = new(Nombre);

    /// <summary>Duración de cada ciclo de procesamiento del worker SUNAT, en milisegundos.</summary>
    public static readonly Histogram<double> DuracionCicloSunat = Medidor.CreateHistogram<double>("invoicesystem.worker.sunat.ciclo.duracion", "ms");

    /// <summary>Duración de cada ciclo de un trabajo del Worker (etiqueta <c>trabajo</c>), en milisegundos.</summary>
    public static readonly Histogram<double> DuracionCicloTrabajo = Medidor.CreateHistogram<double>("invoicesystem.worker.ciclo.duracion", "ms");

    /// <summary>Duración de las solicitudes HTTP (etiquetas: método, ruta como plantilla y código), en milisegundos.</summary>
    public static readonly Histogram<double> DuracionSolicitud = Medidor.CreateHistogram<double>("invoicesystem.api.solicitud.duracion", "ms");

    /// <summary>Notificaciones de pasarelas procesadas (etiquetas: pasarela y resultado, sin datos del pago).</summary>
    public static readonly Counter<long> NotificacionesPago = Medidor.CreateCounter<long>("invoicesystem.pagos.notificaciones");

    /// <summary>Eventos técnicos descartados porque la cola estaba llena o la base de datos no respondió.</summary>
    public static readonly Counter<long> EventosTecnicosDescartados = Medidor.CreateCounter<long>("invoicesystem.eventos-tecnicos.descartados");
}