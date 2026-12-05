namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de la suscripción de una cuenta.
/// </summary>
public enum EstadoSuscripcion : byte
{
    Prueba = 1,
    Activa = 2,
    /// <summary>
    /// Solo lectura: puede consultar y descargar, no emitir.
    /// </summary>
    Vencida = 3,
    Cancelada = 4,

    /// <summary>Acceso de emisión suspendido por una incidencia de pago pendiente de revisión.</summary>
    Suspendida = 5
}