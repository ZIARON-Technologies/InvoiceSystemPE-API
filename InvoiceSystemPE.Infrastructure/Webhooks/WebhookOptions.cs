namespace InvoiceSystemPE.Infrastructure.Webhooks;

/// <summary>
/// Configuración del envío de webhooks (sección <c>Webhooks</c>).
/// </summary>
public sealed class WebhookOptions
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Section = "Webhooks";

    /// <summary>
    /// Tiempo máximo de espera de cada envío, en segundos.
    /// </summary>
    public int WaitSeconds { get; set; } = 15;

    /// <summary>
    /// Bytes de la respuesta del cliente que se guardan en el historial.
    /// </summary>
    public int ResponseBytes { get; set; } = 2048;
}