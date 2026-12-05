namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Exportación OpenTelemetry (trazas y métricas) hacia un recolector OTLP (OpenTelemetry Collector, Datadog Agent,
/// Azure Monitor, etc.). Apagada por defecto; el destino real se configura en el despliegue.
/// </summary>
public sealed class OpcionesOpenTelemetry
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "OpenTelemetry";

    /// <summary>Activa la exportación.</summary>
    public bool Habilitado { get; set; }

    /// <summary>URL del recolector OTLP (por ejemplo, http://localhost:4317 para gRPC).</summary>
    public string Endpoint { get; set; }

    /// <summary>grpc o http/protobuf.</summary>
    public string Protocolo { get; set; } = "grpc";

    /// <summary>Fracción de trazas que se muestrean (0 a 1). Respeta la decisión del servicio que llama.</summary>
    public double FraccionMuestreo { get; set; } = 0.1;

    /// <summary>
    /// Conserva el texto de las consultas SQL en las trazas. Apagado por defecto: aunque los valores viajan como
    /// parámetros, el texto revela la estructura y no aporta los planes de ejecución.
    /// </summary>
    public bool IncluirTextoSql { get; set; }

    /// <summary>Entorno que se informa en <c>deployment.environment.name</c>.</summary>
    public string Entorno { get; set; }

    /// <summary>
    /// Valida la configuración cuando está habilitada.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si un valor no es válido.</exception>
    public void Validar()
    {
        if (!Habilitado)
        {
            return;
        }

        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(url.UserInfo))
        {
            throw new InvalidOperationException("OpenTelemetry:Endpoint debe ser una URL http(s) sin credenciales.");
        }

        if (Protocolo is not ("grpc" or "http/protobuf"))
        {
            throw new InvalidOperationException("OpenTelemetry:Protocolo debe ser grpc o http/protobuf.");
        }

        if (FraccionMuestreo is < 0 or > 1 || double.IsNaN(FraccionMuestreo))
        {
            throw new InvalidOperationException("OpenTelemetry:FraccionMuestreo debe estar entre 0 y 1.");
        }
    }
}