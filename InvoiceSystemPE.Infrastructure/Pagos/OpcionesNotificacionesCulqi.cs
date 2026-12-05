namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Opciones de autenticación y tamaño de notificaciones de prueba de Culqi.</summary>
public sealed class OpcionesNotificacionesCulqi
{
    /// <summary>Indica si se reciben notificaciones de prueba.</summary>
    public bool Habilitado { get; set; }

    /// <summary>Usuario de autenticación, procedente de configuración segura.</summary>
    public string Usuario { get; set; }

    /// <summary>Clave de autenticación, procedente de configuración segura.</summary>
    public string Clave { get; set; }

    /// <summary>Límite de bytes para el cuerpo recibido.</summary>
    public int MaxBytes { get; set; }
}