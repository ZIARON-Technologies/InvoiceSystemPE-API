namespace InvoiceSystemPE.Infrastructure.Webhooks;

/// <summary>
/// Configuración del envío de webhooks (sección <c>Webhooks</c>).
/// </summary>
public sealed class OpcionesWebhooks
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "Webhooks";

    /// <summary>
    /// Tiempo máximo de espera de cada envío, en segundos.
    /// </summary>
    public int SegundosEspera { get; set; } = 15;

    /// <summary>
    /// Bytes de la respuesta del cliente que se guardan en el historial.
    /// </summary>
    public int BytesRespuesta { get; set; } = 2048;
}