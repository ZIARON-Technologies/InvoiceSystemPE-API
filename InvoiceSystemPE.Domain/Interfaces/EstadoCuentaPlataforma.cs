namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Estado operativo de la suscripción actual de una cuenta.</summary>
public enum EstadoCuentaPlataforma
{
    /// <summary>No tiene una suscripción iniciada.</summary>
    SinSuscripcion = 1,

    /// <summary>Prueba vigente.</summary>
    Prueba = 2,

    /// <summary>Plan pagado vigente.</summary>
    Activa = 3,

    /// <summary>Prueba o plan vencidos.</summary>
    Vencida = 4,

    /// <summary>Suscripción cancelada.</summary>
    Cancelada = 5,

    /// <summary>Suscripción suspendida por una incidencia de pago.</summary>
    Suspendida = 6,

    /// <summary>Estado no reconocido que requiere revisión.</summary>
    Desconocida = 7
}