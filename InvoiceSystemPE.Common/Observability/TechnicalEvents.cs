namespace InvoiceSystemPE.Common.Observability;

/// <summary>Orígenes y tipos de los eventos técnicos (fallos, lentitud), separados de la auditoría de negocio.</summary>
public static class TechnicalEvents
{
    /// <summary>La API (solicitudes HTTP).</summary>
    public const string ApiSource = "api";

    /// <summary>Los trabajos del Worker.</summary>
    public const string WorkerSource = "worker";

    /// <summary>El navegador del usuario (errores reportados por el frontend).</summary>
    public const string BrowserSource = "browser";

    /// <summary>Excepción no controlada en una solicitud.</summary>
    public const string ControlledNotError = "unhandled-error";

    /// <summary>Una operación superó su tiempo de espera.</summary>
    public const string ExhaustedTime = "timed-out";

    /// <summary>Una solicitud tardó más que el umbral configurado.</summary>
    public const string SlowRequest = "slow-request";

    /// <summary>Un ciclo de un trabajo del Worker falló.</summary>
    public const string FailedWork = "job-failed";

    /// <summary>Error reportado por el navegador.</summary>
    public const string ClientError = "client-error";

    /// <summary>Orígenes admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> Sources = [ApiSource, WorkerSource, BrowserSource];

    /// <summary>Tipos admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> Types = [ControlledNotError, ExhaustedTime, SlowRequest, FailedWork, ClientError];
}