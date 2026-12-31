namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Opciones de autenticación y tamaño de notificaciones de prueba de Culqi.</summary>
public sealed class CulqiNotificationOptions
{
    /// <summary>Indica si se reciben notificaciones de prueba.</summary>
    public bool Enabled { get; set; }

    /// <summary>Usuario de autenticación, procedente de configuración segura.</summary>
    public string User { get; set; }

    /// <summary>Clave de autenticación, procedente de configuración segura.</summary>
    public string Password { get; set; }

    /// <summary>Límite de bytes para el cuerpo recibido.</summary>
    public int MaxBytes { get; set; }
}