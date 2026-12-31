namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Configuración de sesión Izipay; la clave API debe suministrarse mediante secretos.</summary>
public sealed class IzipaySessionOptions
{
    /// <summary>Sección de configuración del proveedor.</summary>
    public const string Section = "Payments:Izipay";

    /// <summary>Habilita la preparación de sesiones después de validar el contrato y el entorno.</summary>
    public bool Enabled { get; set; }

    /// <summary>URL HTTPS completa de la operación de token del entorno configurado.</summary>
    public string SessionUrl { get; set; }

    /// <summary>Tiempo máximo de espera para la solicitud en segundos.</summary>
    public int WaitSeconds { get; set; }

    /// <summary>Tamaño máximo en bytes de la respuesta JSON.</summary>
    public int MaxResponseBytes { get; set; }

    /// <summary>Código del comercio afiliado.</summary>
    public string MerchantCode { get; set; }

    /// <summary>Clave API de sesión del comercio, almacenada fuera del repositorio.</summary>
    public string ApiKey { get; set; }

    /// <summary>Recibe notificaciones (IPN). Apagado por defecto: habilitar solo tras validar el contrato en el ambiente de pruebas.</summary>
    public bool EnabledNotifications { get; set; }

    /// <summary>Clave hash con la que Izipay firma las notificaciones, almacenada fuera del repositorio (user-secrets / Key Vault).</summary>
    public string HashKey { get; set; }

    /// <summary>Tamaño máximo en bytes del cuerpo de una notificación.</summary>
    public int MaxNotificationBytes { get; set; }

    /// <summary>Clave pública RSA del panel del comercio (<c>keyRSA</c> del formulario). Es pública; no es la clave API ni la clave hash.</summary>
    public string RsaPublicKey { get; set; }

    /// <summary>URL pública HTTPS de <c>api/notifications/izipay</c> para entregarla al formulario, si el contrato la admite.</summary>
    public string NotificationUrl { get; set; }
}