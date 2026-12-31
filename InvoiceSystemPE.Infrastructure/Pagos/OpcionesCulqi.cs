namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Configuración para el adaptador de pruebas de Culqi; la clave privada proviene de un almacén seguro.</summary>
public sealed class OpcionesCulqi
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Culqi";

    /// <summary>Habilita la preparación del checkout solo cuando su confirmación esté implementada y validada.</summary>
    public bool Habilitado { get; set; }

    /// <summary>URL HTTPS del proveedor.</summary>
    public string UrlBase { get; set; }

    /// <summary>Ruta relativa del servicio de órdenes.</summary>
    public string RutaOrdenes { get; set; }

    /// <summary>Ruta relativa del servicio de eventos.</summary>
    public string RutaEventos { get; set; }

    /// <summary>Ruta relativa del servicio de cargos.</summary>
    public string RutaCargos { get; set; }

    /// <summary>Ruta relativa para registrar clientes en el entorno de pruebas.</summary>
    public string RutaClientes { get; set; }

    /// <summary>Ruta relativa para registrar tarjetas tokenizadas en el entorno de pruebas.</summary>
    public string RutaTarjetas { get; set; }

    /// <summary>Habilita expresamente el registro de tarjetas de prueba.</summary>
    public bool HabilitarTarjetasPrueba { get; set; }

    /// <summary>Habilita expresamente el adaptador de cargos de prueba.</summary>
    public bool HabilitarCargosPrueba { get; set; }

    /// <summary>Habilita expresamente el adaptador de cargos recurrentes de prueba.</summary>
    public bool HabilitarCargosRecurrentesPrueba { get; set; }

    /// <summary>Descripción comercial incluida en las órdenes de prueba.</summary>
    public string DescripcionOrden { get; set; }

    /// <summary>Clave privada de pruebas; no se almacena en JSON versionado.</summary>
    public string ClavePrivada { get; set; }

    /// <summary>Clave pública de pruebas para el checkout.</summary>
    public string ClavePublica { get; set; }

    /// <summary>Vigencia máxima de la orden de prueba, en minutos.</summary>
    public int MinutosVigencia { get; set; }

    /// <summary>Tiempo máximo de una solicitud, en segundos.</summary>
    public int SegundosEspera { get; set; }

    /// <summary>Parámetros de recepción de eventos de la pasarela.</summary>
    public OpcionesNotificacionesCulqi Notificaciones { get; set; } = new();

    /// <summary>
    /// Continuación 3DS (sección <c>Pagos:Culqi:Autenticacion3DS</c>). Apagada y sin contrato por defecto: los valores del
    /// desafío deben venir de la confirmación escrita de Culqi y de la prueba en sandbox, no de suposiciones.
    /// </summary>
    public OpcionesAutenticacion3DSCulqi Autenticacion3DS { get; set; } = new();
}