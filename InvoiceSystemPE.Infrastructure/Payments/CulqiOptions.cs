namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Configuración para el adaptador de pruebas de Culqi; la clave privada proviene de un almacén seguro.</summary>
public sealed class CulqiOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Culqi";

    /// <summary>Habilita la preparación del checkout solo cuando su confirmación esté implementada y validada.</summary>
    public bool Enabled { get; set; }

    /// <summary>URL HTTPS del proveedor.</summary>
    public string UrlBase { get; set; }

    /// <summary>Ruta relativa del servicio de órdenes.</summary>
    public string OrderPath { get; set; }

    /// <summary>Ruta relativa del servicio de eventos.</summary>
    public string EventPath { get; set; }

    /// <summary>Ruta relativa del servicio de cargos.</summary>
    public string ChargePath { get; set; }

    /// <summary>Ruta relativa para registrar clientes en el entorno de pruebas.</summary>
    public string CustomerPath { get; set; }

    /// <summary>Ruta relativa para registrar tarjetas tokenizadas en el entorno de pruebas.</summary>
    public string CardPath { get; set; }

    /// <summary>Habilita expresamente el registro de tarjetas de prueba.</summary>
    public bool EnableTestCards { get; set; }

    /// <summary>Habilita expresamente el adaptador de cargos de prueba.</summary>
    public bool EnableTestCharges { get; set; }

    /// <summary>Habilita expresamente el adaptador de cargos recurrentes de prueba.</summary>
    public bool EnableTestRecurringCharges { get; set; }

    /// <summary>Descripción comercial incluida en las órdenes de prueba.</summary>
    public string OrderDescription { get; set; }

    /// <summary>Clave privada de pruebas; no se almacena en JSON versionado.</summary>
    public string PrivateKey { get; set; }

    /// <summary>Clave pública de pruebas para el checkout.</summary>
    public string PublicKey { get; set; }

    /// <summary>Vigencia máxima de la orden de prueba, en minutos.</summary>
    public int ValidityMinutes { get; set; }

    /// <summary>Tiempo máximo de una solicitud, en segundos.</summary>
    public int WaitSeconds { get; set; }

    /// <summary>Parámetros de recepción de eventos de la pasarela.</summary>
    public CulqiNotificationOptions Notifications { get; set; } = new();

    /// <summary>
    /// Continuación 3DS (sección <c>Payments:Culqi:ThreeDsAuthentication</c>). Apagada y sin contrato por defecto: los valores del
    /// desafío deben venir de la confirmación escrita de Culqi y de la prueba en sandbox, no de suposiciones.
    /// </summary>
    public Culqi3DsAuthenticationOptions ThreeDsAuthentication { get; set; } = new();
}