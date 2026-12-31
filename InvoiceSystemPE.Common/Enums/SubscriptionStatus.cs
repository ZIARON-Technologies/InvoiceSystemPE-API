namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de la suscripción de una cuenta.
/// </summary>
public enum SubscriptionStatus : byte
{
    /// <summary>
    /// Período de prueba.
    /// </summary>
    Test = 1,
    /// <summary>
    /// Suscripción pagada y vigente.
    /// </summary>
    Active = 2,
    /// <summary>
    /// Solo lectura: puede consultar y descargar, no emitir.
    /// </summary>
    Expired = 3,
    /// <summary>
    /// Cancelada por el titular o por la plataforma.
    /// </summary>
    Canceled = 4,

    /// <summary>Acceso de emisión suspendido por una incidencia de pago pendiente de revisión.</summary>
    Suspended = 5
}