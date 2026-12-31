using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.WebAPI.Settings;

/// <summary>
/// Límites de peticiones (sección <c>RateLimit</c>), configurables por ambiente. Se validan al iniciar la API: sin
/// esta sección o con valores inválidos, la API no arranca. Cada usuario con sesión tiene su propia cuota; sin
/// sesión, la cuota es por IP.
/// </summary>
public sealed class RateLimitOptions
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Section = "RateLimit";

    /// <summary>
    /// Duración de la ventana de conteo, en segundos (1 a 3600).
    /// </summary>
    public int WindowSeconds { get; init; }

    /// <summary>
    /// Peticiones permitidas por ventana a cualquier endpoint (límite global).
    /// </summary>
    public int GeneralRequestsPerWindow { get; init; }

    /// <summary>
    /// Intentos por ventana en registro, inicio de sesión y recuperar contraseña (por IP, contra fuerza bruta).
    /// </summary>
    public int AuthenticationAttemptsPerWindow { get; init; }

    /// <summary>
    /// Emisiones y reenvíos a SUNAT por ventana (por usuario).
    /// </summary>
    public int IssuanceOperationsPerWindow { get; init; }

    /// <summary>Solicitudes por ventana para cada API key autenticada.</summary>
    public int IntegrationApiRequestsPerWindow { get; init; }

    /// <summary>Errores del navegador que se aceptan por ventana desde una misma IP.</summary>
    public int ClientErrorsPerWindow { get; init; }

    /// <summary>
    /// Comprueba que la ventana esté entre 1 y 3600 segundos y que todos los límites sean mayores que cero.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si algún valor no es válido.</exception>
    public void Validate()
    {
        if (WindowSeconds is < 1 or > 3600
            || GeneralRequestsPerWindow < 1
            || AuthenticationAttemptsPerWindow < 1
            || IssuanceOperationsPerWindow < 1
            || IntegrationApiRequestsPerWindow < 1
            || ClientErrorsPerWindow < 1)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message124);
        }
    }
}