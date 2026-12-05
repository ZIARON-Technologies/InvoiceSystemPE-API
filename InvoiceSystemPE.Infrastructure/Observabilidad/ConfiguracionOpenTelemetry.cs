using InvoiceSystemPE.Common.Observabilidad;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>Registro portable de OpenTelemetry para la API y el Worker.</summary>
public static class ConfiguracionOpenTelemetry
{
    /// <summary>
    /// Registra trazas y métricas del sistema (<see cref="TelemetriaSistema"/>), del cliente HTTP y de SQL Server, y
    /// las exporta por OTLP cuando <c>OpenTelemetry:Habilitado</c> es verdadero. Sin habilitar no registra nada.
    /// </summary>
    /// <param name="services">Servicios.</param>
    /// <param name="configuracion">Configuración.</param>
    /// <param name="servicio">Nombre del servicio (InvoiceSystemPE.WebAPI o InvoiceSystemPE.Worker).</param>
    /// <param name="trazasAdicionales">Instrumentación propia del host (por ejemplo, ASP.NET Core).</param>
    /// <param name="metricasAdicionales">Medidores propios del host.</param>
    /// <returns>Los servicios.</returns>
    public static IServiceCollection AddTelemetriaExportable(this IServiceCollection services, IConfiguration configuracion, string servicio,
        Action<TracerProviderBuilder> trazasAdicionales = null, Action<MeterProviderBuilder> metricasAdicionales = null)
    {
        var opciones = configuracion.GetSection(OpcionesOpenTelemetry.Seccion).Get<OpcionesOpenTelemetry>() ?? new OpcionesOpenTelemetry();
        opciones.Validar();
        if (!opciones.Habilitado)
        {
            return services;
        }

        var protocolo = opciones.Protocolo == "grpc" ? OtlpExportProtocol.Grpc : OtlpExportProtocol.HttpProtobuf;
        void Exportador(OtlpExporterOptions o)
        {
            o.Endpoint = new Uri(opciones.Endpoint);
            o.Protocol = protocolo;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(servicio).AddAttributes([new("deployment.environment.name", opciones.Entorno ?? "sin-definir")]))
            .WithTracing(t =>
            {
                t.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(opciones.FraccionMuestreo)))
                    .AddSource(TelemetriaSistema.Nombre)
                    .AddHttpClientInstrumentation(o => o.RecordException = false)
                    .AddSqlClientInstrumentation(o => o.RecordException = false);
                trazasAdicionales?.Invoke(t);
                t.AddProcessor(new ProcesadorDatosSensibles(opciones.IncluirTextoSql))
                    .AddOtlpExporter(Exportador);
            })
            .WithMetrics(m =>
            {
                m.AddMeter(TelemetriaSistema.Nombre)
                    .AddHttpClientInstrumentation();
                metricasAdicionales?.Invoke(m);
                m.AddOtlpExporter(Exportador);
            });

        return services;
    }
}