namespace InvoiceSystemPE.Common.Enums;

/// <summary>Estado de una entrega de webhook.</summary>
public enum WebhookDeliveryStatus : byte
{
    /// <summary>
    /// Pendiente de enviar.
    /// </summary>
    Pending = 1,
    /// <summary>
    /// Entregado: el destino respondió con éxito.
    /// </summary>
    Delivered = 2,
    /// <summary>
    /// Falló y se volverá a intentar.
    /// </summary>
    Retrying = 3,
    /// <summary>
    /// Falló y se agotaron los reintentos.
    /// </summary>
    Failed = 4
}