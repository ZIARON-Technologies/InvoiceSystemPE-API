using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DocumentQuery;
using InvoiceSystemPE.Infrastructure.Payments;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>
/// Comprueba los servicios externos con una petición GET sin credenciales: cualquier respuesta por debajo de 500 cuenta
/// como disponible (un 401 o un 404 también prueban que el servicio contesta). A SUNAT se le pide el WSDL; a las
/// pasarelas y demás servicios, solo su dirección raíz, para no tocar ninguna operación. Se comprueba cada servicio que tenga
/// dirección, esté encendido o no en este ambiente (lo indica <c>habilitado</c>). El resultado se guarda un minuto en
/// caché.
/// </summary>
public sealed class ExternalServiceChecker(IHttpClientFactory clients, IMemoryCache cache, IConfiguration settings, TimeProvider clock, ILogger<ExternalServiceChecker> logger) : IExternalServiceChecker
{
    /// <summary>Nombre del cliente HTTP de estas comprobaciones.</summary>
    public const string HttpCurrentClient = "ServiciosExternos";

    /// <summary>Clave de la caché.</summary>
    private const string CacheKey = "monitoreo:servicios-externos";

    /// <summary>Sección de configuración de SUNAT (vive en el proyecto Sunat, que esta capa no referencia).</summary>
    private const string SunatSection = "Sunat";

    /// <summary>Sección de configuración del correo.</summary>
    private const string EmailSection = "Email";

    /// <summary>Transporte de correo que usa Azure Communication Services.</summary>
    private const string AzureTransport = "Azure";

    /// <summary>Prefijo de la dirección dentro de la cadena de conexión de Azure Communication Services.</summary>
    private const string EndpointKey = "endpoint=";

    /// <summary>Consulta que devuelve la descripción de un servicio SOAP de SUNAT.</summary>
    private const string WsdlQuery = "?wsdl";

    /// <summary>Primer código HTTP que indica un error del servidor.</summary>
    private const int ServerError = 500;

    /// <summary>Tiempo que se reutiliza una comprobación.</summary>
    private static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(1);

    /// <summary>Tiempo máximo de cada comprobación.</summary>
    private static readonly TimeSpan MaxTime = TimeSpan.FromSeconds(5);

    /// <summary>Comprueba cada servicio (o devuelve la comprobación del último minuto).</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    public async Task<ExternalServicesCheck> VerifyAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out ExternalServicesCheck saved))
        {
            return saved;
        }

        var checks = Destinations().Select(destination => CheckAsync(destination.Name, destination.Enabled, destination.Url, cancellationToken)).ToList();
        var services = await Task.WhenAll(checks);
        var result = new ExternalServicesCheck(clock.GetUtcNow().UtcDateTime, [.. services]);
        cache.Set(CacheKey, result, CacheTime);

        return result;
    }

    /// <summary>Servicios a comprobar: si la aplicación los usa en este ambiente y su dirección (nula si no tiene).</summary>
    /// <returns>Nombre, uso y dirección de cada servicio, en orden fijo.</returns>
    private List<(string Name, bool Enabled, string Url)> Destinations()
    {
        var azureEmail = string.Equals(settings[$"{EmailSection}:Transport"], AzureTransport, StringComparison.OrdinalIgnoreCase);
        var documentQuery = !string.IsNullOrWhiteSpace(settings[$"{DocumentQueryOptions.Section}:Token"]);

        return
        [
            ("sunatBeta", true, WithWsdl(settings[$"{SunatSection}:UrlBeta"])),
            ("productionSunat", true, WithWsdl(settings[$"{SunatSection}:ProductionUrl"])),
            ("sunatGre", true, Root(settings[$"{SunatSection}:Gre:ServiceUrl"])),
            ("izipay", Enabled(IzipaySessionOptions.Section), Root(settings[$"{IzipaySessionOptions.Section}:SessionUrl"])),
            ("culqi", Enabled(CulqiOptions.Section), Root(settings[$"{CulqiOptions.Section}:UrlBase"])),
            ("email", azureEmail, Root(EmailEndpoint())),
            ("documentQuery", documentQuery, Root(settings[$"{DocumentQueryOptions.Section}:UrlBase"]))
        ];
    }

    /// <summary>
    /// Dirección de Azure Communication Services: <c>Email:Azure:Endpoint</c> o, si no está, la parte
    /// <c>endpoint=</c> de la cadena de conexión. Solo se toma la dirección; la clave de acceso nunca se lee ni se envía.
    /// </summary>
    /// <returns>La dirección del recurso, o nula si no hay ninguna.</returns>
    private string EmailEndpoint()
    {
        var endpoint = settings[$"{EmailSection}:Azure:Endpoint"];
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            return endpoint;
        }

        var text = settings[$"{EmailSection}:Azure:ConnectionString"] ?? string.Empty;
        return text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => part.StartsWith(EndpointKey, StringComparison.OrdinalIgnoreCase))
            .Select(part => part[EndpointKey.Length..])
            .FirstOrDefault();
    }

    /// <summary>Indica si la sección tiene <c>Habilitado = true</c>.</summary>
    /// <param name="section">Sección de configuración.</param>
    /// <returns><c>true</c> si el servicio está habilitado.</returns>
    private bool Enabled(string section)
    {
        return bool.TryParse(settings[$"{section}:Enabled"], out var enabled) && enabled;
    }

    /// <summary>Dirección del WSDL de un servicio SOAP, o nulo si no hay dirección válida.</summary>
    /// <param name="url">Dirección del servicio.</param>
    /// <returns>La dirección con <c>?wsdl</c>.</returns>
    private static string WithWsdl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.GetLeftPart(UriPartial.Path) + WsdlQuery : null;
    }

    /// <summary>Dirección raíz (esquema y servidor), o nulo si no hay dirección válida.</summary>
    /// <param name="url">Dirección configurada.</param>
    /// <returns>La dirección raíz.</returns>
    private static string Root(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.GetLeftPart(UriPartial.Authority) + "/" : null;
    }

    /// <summary>Hace la petición con tiempo máximo y mide cuánto tardó.</summary>
    /// <param name="name">Nombre del servicio.</param>
    /// <param name="enabled">Indica si la aplicación usa el servicio en este ambiente.</param>
    /// <param name="url">Dirección a consultar; nula si el servicio no está configurado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado del servicio.</returns>
    private async Task<CheckedExternalService> CheckAsync(string name, bool enabled, string url, CancellationToken cancellationToken)
    {
        if (url is null)
        {
            return new CheckedExternalService(name, enabled, CheckedExternalService.WithoutConfigure, null);
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(MaxTime);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await clients.CreateClient(HttpCurrentClient).GetAsync(url, HttpCompletionOption.ResponseHeadersRead, limit.Token);
            var available = (int)response.StatusCode < ServerError;
            if (!available)
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message059, name, (int)response.StatusCode);
            }

            return new CheckedExternalService(name, enabled, available ? CheckedExternalService.Available : CheckedExternalService.NotAvailable, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message060, name);
            return new CheckedExternalService(name, enabled, CheckedExternalService.NotAvailable, stopwatch.ElapsedMilliseconds);
        }
    }
}