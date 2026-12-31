using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.ConsultaDocumentos;
using InvoiceSystemPE.Infrastructure.Pagos;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Comprueba los servicios externos con una petición GET sin credenciales: cualquier respuesta por debajo de 500 cuenta
/// como disponible (un 401 o un 404 también prueban que el servicio contesta). A SUNAT se le pide el WSDL; a las
/// pasarelas y demás servicios, solo su dirección raíz, para no tocar ninguna operación. El resultado se guarda un
/// minuto en caché.
/// </summary>
public sealed class VerificadorServiciosExternos(IHttpClientFactory clientes, IMemoryCache cache, IConfiguration configuracion, TimeProvider reloj, ILogger<VerificadorServiciosExternos> logger) : IVerificadorServiciosExternos
{
    /// <summary>Nombre del cliente HTTP de estas comprobaciones.</summary>
    public const string ClienteHttp = "ServiciosExternos";

    /// <summary>Clave de la caché.</summary>
    private const string ClaveCache = "monitoreo:servicios-externos";

    /// <summary>Sección de configuración de SUNAT (vive en el proyecto Sunat, que esta capa no referencia).</summary>
    private const string SeccionSunat = "Sunat";

    /// <summary>Sección de configuración del correo.</summary>
    private const string SeccionCorreo = "Correo";

    /// <summary>Transporte de correo que usa Azure Communication Services.</summary>
    private const string TransporteAzure = "Azure";

    /// <summary>Consulta que devuelve la descripción de un servicio SOAP de SUNAT.</summary>
    private const string ConsultaWsdl = "?wsdl";

    /// <summary>Primer código HTTP que indica un error del servidor.</summary>
    private const int ErrorServidor = 500;

    /// <summary>Tiempo que se reutiliza una comprobación.</summary>
    private static readonly TimeSpan TiempoCache = TimeSpan.FromMinutes(1);

    /// <summary>Tiempo máximo de cada comprobación.</summary>
    private static readonly TimeSpan TiempoMaximo = TimeSpan.FromSeconds(5);

    /// <summary>Comprueba cada servicio (o devuelve la comprobación del último minuto).</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    public async Task<ServiciosExternosVerificados> VerificarAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(ClaveCache, out ServiciosExternosVerificados guardado))
        {
            return guardado;
        }

        var comprobaciones = Destinos().Select(destino => ComprobarAsync(destino.Nombre, destino.Url, cancellationToken)).ToList();
        var servicios = await Task.WhenAll(comprobaciones);
        var resultado = new ServiciosExternosVerificados(reloj.GetUtcNow().UtcDateTime, [.. servicios]);
        cache.Set(ClaveCache, resultado, TiempoCache);

        return resultado;
    }

    /// <summary>Servicios a comprobar con su dirección; sin dirección, el servicio está sin configurar.</summary>
    /// <returns>Nombre y dirección de cada servicio, en orden fijo.</returns>
    private List<(string Nombre, string Url)> Destinos()
    {
        var correoAzure = string.Equals(configuracion[$"{SeccionCorreo}:Transporte"], TransporteAzure, StringComparison.OrdinalIgnoreCase);
        var consultaDocumentos = !string.IsNullOrWhiteSpace(configuracion[$"{OpcionesConsultaDocumentos.Seccion}:Token"]);

        return
        [
            ("sunatBeta", ConWsdl(configuracion[$"{SeccionSunat}:UrlBeta"])),
            ("sunatProduccion", ConWsdl(configuracion[$"{SeccionSunat}:UrlProduccion"])),
            ("sunatGre", Raiz(configuracion[$"{SeccionSunat}:Gre:UrlServicio"])),
            ("izipay", Habilitado(OpcionesSesionIzipay.Seccion) ? Raiz(configuracion[$"{OpcionesSesionIzipay.Seccion}:UrlSesion"]) : null),
            ("culqi", Habilitado(OpcionesCulqi.Seccion) ? Raiz(configuracion[$"{OpcionesCulqi.Seccion}:UrlBase"]) : null),
            ("correo", correoAzure ? Raiz(configuracion[$"{SeccionCorreo}:Azure:Endpoint"]) : null),
            ("consultaDocumentos", consultaDocumentos ? Raiz(configuracion[$"{OpcionesConsultaDocumentos.Seccion}:UrlBase"]) : null)
        ];
    }

    /// <summary>Indica si la sección tiene <c>Habilitado = true</c>.</summary>
    /// <param name="seccion">Sección de configuración.</param>
    /// <returns><c>true</c> si el servicio está habilitado.</returns>
    private bool Habilitado(string seccion)
    {
        return bool.TryParse(configuracion[$"{seccion}:Habilitado"], out var habilitado) && habilitado;
    }

    /// <summary>Dirección del WSDL de un servicio SOAP, o nulo si no hay dirección válida.</summary>
    /// <param name="url">Dirección del servicio.</param>
    /// <returns>La dirección con <c>?wsdl</c>.</returns>
    private static string ConWsdl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.GetLeftPart(UriPartial.Path) + ConsultaWsdl : null;
    }

    /// <summary>Dirección raíz (esquema y servidor), o nulo si no hay dirección válida.</summary>
    /// <param name="url">Dirección configurada.</param>
    /// <returns>La dirección raíz.</returns>
    private static string Raiz(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.GetLeftPart(UriPartial.Authority) + "/" : null;
    }

    /// <summary>Hace la petición con tiempo máximo y mide cuánto tardó.</summary>
    /// <param name="nombre">Nombre del servicio.</param>
    /// <param name="url">Dirección a consultar; nula si el servicio no está configurado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado del servicio.</returns>
    private async Task<ServicioExternoVerificado> ComprobarAsync(string nombre, string url, CancellationToken cancellationToken)
    {
        if (url is null)
        {
            return new ServicioExternoVerificado(nombre, ServicioExternoVerificado.SinConfigurar, null);
        }

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TiempoMaximo);
        var cronometro = Stopwatch.StartNew();

        try
        {
            using var respuesta = await clientes.CreateClient(ClienteHttp).GetAsync(url, HttpCompletionOption.ResponseHeadersRead, limite.Token);
            var disponible = (int)respuesta.StatusCode < ErrorServidor;
            if (!disponible)
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message059, nombre, (int)respuesta.StatusCode);
            }

            return new ServicioExternoVerificado(nombre, disponible ? ServicioExternoVerificado.Disponible : ServicioExternoVerificado.NoDisponible, cronometro.ElapsedMilliseconds);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message060, nombre);
            return new ServicioExternoVerificado(nombre, ServicioExternoVerificado.NoDisponible, cronometro.ElapsedMilliseconds);
        }
    }
}