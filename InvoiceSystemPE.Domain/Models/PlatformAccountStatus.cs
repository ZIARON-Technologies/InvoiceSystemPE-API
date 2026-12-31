namespace InvoiceSystemPE.Domain.Models;

/// <summary>Estado operativo de la suscripción actual de una cuenta.</summary>
public enum PlatformAccountStatus
{
    /// <summary>No tiene una suscripción iniciada.</summary>
    WithoutSubscription = 1,

    /// <summary>Prueba vigente.</summary>
    Test = 2,

    /// <summary>Plan pagado vigente.</summary>
    Active = 3,

    /// <summary>Prueba o plan vencidos.</summary>
    Expired = 4,

    /// <summary>Suscripción cancelada.</summary>
    Canceled = 5,

    /// <summary>Suscripción suspendida por una incidencia de pago.</summary>
    Suspended = 6,

    /// <summary>Estado no reconocido que requiere revisión.</summary>
    Unknown = 7
}