namespace InvoiceSystemPE.Common.Observabilidad;

/// <summary>Orígenes y tipos de los eventos técnicos (fallos, lentitud), separados de la auditoría de negocio.</summary>
public static class EventosTecnicos
{
    /// <summary>La API (solicitudes HTTP).</summary>
    public const string OrigenApi = "api";

    /// <summary>Los trabajos del Worker.</summary>
    public const string OrigenWorker = "worker";

    /// <summary>El navegador del usuario (errores reportados por el frontend).</summary>
    public const string OrigenNavegador = "navegador";

    /// <summary>Excepción no controlada en una solicitud.</summary>
    public const string ErrorNoControlado = "error-no-controlado";

    /// <summary>Una operación superó su tiempo de espera.</summary>
    public const string TiempoAgotado = "tiempo-agotado";

    /// <summary>Una solicitud tardó más que el umbral configurado.</summary>
    public const string SolicitudLenta = "solicitud-lenta";

    /// <summary>Un ciclo de un trabajo del Worker falló.</summary>
    public const string TrabajoFallido = "trabajo-fallido";

    /// <summary>Error reportado por el navegador.</summary>
    public const string ErrorCliente = "error-cliente";

    /// <summary>Orígenes admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> Origenes = [OrigenApi, OrigenWorker, OrigenNavegador];

    /// <summary>Tipos admitidos, para validar filtros.</summary>
    public static readonly IReadOnlyList<string> Tipos = [ErrorNoControlado, TiempoAgotado, SolicitudLenta, TrabajoFallido, ErrorCliente];
}