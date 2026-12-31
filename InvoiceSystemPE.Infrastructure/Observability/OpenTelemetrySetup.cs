using InvoiceSystemPE.Common.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>Registro portable de OpenTelemetry para la API y el Worker.</summary>
public static class OpenTelemetrySetup
{
    /// <summary>
    /// Registra trazas y métricas del sistema (<see cref="SystemTelemetry"/>), del cliente HTTP y de SQL Server, y
    /// las exporta por OTLP cuando <c>OpenTelemetry:Habilitado</c> es verdadero. Sin habilitar no registra nada.
    /// </summary>
    /// <param name="services">Servicios.</param>
    /// <param name="settings">Configuración.</param>
    /// <param name="service">Nombre del servicio (InvoiceSystemPE.WebAPI o InvoiceSystemPE.Worker).</param>
    /// <param name="additionalTraces">Instrumentación propia del host (por ejemplo, ASP.NET Core).</param>
    /// <param name="additionalMetrics">Medidores propios del host.</param>
    /// <returns>Los servicios.</returns>
    public static IServiceCollection ExportableTelemetryAdd(this IServiceCollection services, IConfiguration settings, string service,
        Action<TracerProviderBuilder> additionalTraces = null, Action<MeterProviderBuilder> additionalMetrics = null)
    {
        var options = settings.GetSection(OpenTelemetryOptions.Section).Get<OpenTelemetryOptions>() ?? new OpenTelemetryOptions();
        options.Validate();
        if (!options.Enabled)
        {
            return services;
        }

        var protocol = options.Protocol == "grpc" ? OtlpExportProtocol.Grpc : OtlpExportProtocol.HttpProtobuf;
        void Exporter(OtlpExporterOptions o)
        {
            o.Endpoint = new Uri(options.Endpoint);
            o.Protocol = protocol;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(service).AddAttributes([new("deployment.environment.name", options.Environment ?? "undefined")]))
            .WithTracing(t =>
            {
                t.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(options.SamplingFraction)))
                    .AddSource(SystemTelemetry.Name)
                    .AddHttpClientInstrumentation(o => o.RecordException = false)
                    .AddSqlClientInstrumentation(o => o.RecordException = false);
                additionalTraces?.Invoke(t);
                t.AddProcessor(new SensitiveDataProcessor(options.IncludeSqlText))
                    .AddOtlpExporter(Exporter);
            })
            .WithMetrics(m =>
            {
                m.AddMeter(SystemTelemetry.Name)
                    .AddHttpClientInstrumentation();
                additionalMetrics?.Invoke(m);
                m.AddOtlpExporter(Exporter);
            });

        return services;
    }
}