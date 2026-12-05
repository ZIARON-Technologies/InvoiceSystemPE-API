namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Configuración de sesión Izipay; la clave API debe suministrarse mediante secretos.</summary>
public sealed class OpcionesSesionIzipay
{
    /// <summary>Sección de configuración del proveedor.</summary>
    public const string Seccion = "Pagos:Izipay";

    /// <summary>Habilita la preparación de sesiones después de validar el contrato y el entorno.</summary>
    public bool Habilitado { get; set; }

    /// <summary>URL HTTPS completa de la operación de token del entorno configurado.</summary>
    public string UrlSesion { get; set; }

    /// <summary>Tiempo máximo de espera para la solicitud en segundos.</summary>
    public int SegundosEspera { get; set; }

    /// <summary>Tamaño máximo en bytes de la respuesta JSON.</summary>
    public int MaxBytesRespuesta { get; set; }

    /// <summary>Código del comercio afiliado.</summary>
    public string CodigoComercio { get; set; }

    /// <summary>Clave API de sesión del comercio, almacenada fuera del repositorio.</summary>
    public string ClaveApi { get; set; }

    /// <summary>Recibe notificaciones (IPN). Apagado por defecto: habilitar solo tras validar el contrato en el ambiente de pruebas.</summary>
    public bool NotificacionesHabilitadas { get; set; }

    /// <summary>Clave hash con la que Izipay firma las notificaciones, almacenada fuera del repositorio (user-secrets / Key Vault).</summary>
    public string ClaveHash { get; set; }

    /// <summary>Tamaño máximo en bytes del cuerpo de una notificación.</summary>
    public int MaxBytesNotificacion { get; set; }

    /// <summary>Clave pública RSA del panel del comercio (<c>keyRSA</c> del formulario). Es pública; no es la clave API ni la clave hash.</summary>
    public string ClaveRsaPublica { get; set; }

    /// <summary>URL pública HTTPS de <c>api/notificaciones/izipay</c> para entregarla al formulario, si el contrato la admite.</summary>
    public string UrlNotificacion { get; set; }
}