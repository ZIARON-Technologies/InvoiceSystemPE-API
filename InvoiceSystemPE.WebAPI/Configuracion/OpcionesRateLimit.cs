namespace InvoiceSystemPE.WebAPI.Configuracion;

/// <summary>
/// Límites de peticiones (sección <c>RateLimit</c>), configurables por ambiente. Se validan al iniciar la API: sin
/// esta sección o con valores inválidos, la API no arranca. Cada usuario con sesión tiene su propia cuota; sin
/// sesión, la cuota es por IP.
/// </summary>
public sealed class OpcionesRateLimit
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "RateLimit";

    /// <summary>
    /// Duración de la ventana de conteo, en segundos (1 a 3600).
    /// </summary>
    public int VentanaSegundos { get; init; }

    /// <summary>
    /// Peticiones permitidas por ventana a cualquier endpoint (límite global).
    /// </summary>
    public int SolicitudesGeneralesPorVentana { get; init; }

    /// <summary>
    /// Intentos por ventana en registro, inicio de sesión y recuperar contraseña (por IP, contra fuerza bruta).
    /// </summary>
    public int IntentosAutenticacionPorVentana { get; init; }

    /// <summary>
    /// Emisiones y reenvíos a SUNAT por ventana (por usuario).
    /// </summary>
    public int OperacionesEmisionPorVentana { get; init; }

    /// <summary>Solicitudes por ventana para cada API key autenticada.</summary>
    public int SolicitudesApiIntegracionPorVentana { get; init; }

    /// <summary>Errores del navegador que se aceptan por ventana desde una misma IP.</summary>
    public int ErroresClientePorVentana { get; init; }

    /// <summary>
    /// Comprueba que la ventana esté entre 1 y 3600 segundos y que todos los límites sean mayores que cero.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si algún valor no es válido.</exception>
    public void Validar()
    {
        if (VentanaSegundos is < 1 or > 3600
            || SolicitudesGeneralesPorVentana < 1
            || IntentosAutenticacionPorVentana < 1
            || OperacionesEmisionPorVentana < 1
            || SolicitudesApiIntegracionPorVentana < 1
            || ErroresClientePorVentana < 1)
        {
            throw new InvalidOperationException("La configuración RateLimit debe tener una ventana válida y límites mayores que cero.");
        }
    }
}