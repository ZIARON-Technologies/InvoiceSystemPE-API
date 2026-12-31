using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Webhooks;

/// <summary>
/// Envía los webhooks con un <see cref="HttpClient"/> protegido contra SSRF: resuelve el nombre al conectar y solo
/// abre la conexión si todas sus IPs son públicas (así un nombre que apunta a la red interna o un cambio de DNS
/// entre la validación y el envío no sirven), no sigue redirecciones, no usa proxy ni cookies y guarda solo el
/// inicio de la respuesta.
/// </summary>
/// <param name="cliente">Cliente creado con <see cref="CrearManejador"/>.</param>
/// <param name="opciones">Tiempo de espera y tamaño de la respuesta.</param>
public sealed class EnvioWebhooks(HttpClient cliente, IOptions<OpcionesWebhooks> opciones) : IEnvioWebhooks
{
    /// <inheritdoc />
    public async Task<RespuestaWebhook> EnviarAsync(string url, string carga, IReadOnlyDictionary<string, string> cabeceras, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !DireccionesRed.EsHostPublico(uri.Host))
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message109);
        }

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(carga, Encoding.UTF8, "application/json")
        };
        foreach (var (nombre, valor) in cabeceras ?? new Dictionary<string, string>())
        {
            solicitud.Headers.TryAddWithoutValidation(nombre, valor);
        }

        using var espera = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        espera.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(opciones.Value.SegundosEspera, 1, 60)));
        using var respuesta = await cliente.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, espera.Token);
        var cuerpo = await LeerInicioAsync(respuesta.Content, Math.Clamp(opciones.Value.BytesRespuesta, 0, 16384), espera.Token);
        return new RespuestaWebhook((int)respuesta.StatusCode, cuerpo);
    }

    /// <summary>
    /// Manejador HTTP del envío: conexión solo a IPs públicas, sin redirecciones, sin proxy y sin cookies.
    /// </summary>
    /// <returns>Manejador para registrar con <c>ConfigurePrimaryHttpMessageHandler</c>.</returns>
    public static SocketsHttpHandler CrearManejador()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = ConectarAsync
        };
    }

    /// <summary>
    /// Resuelve el nombre y devuelve sus IPs solo si todas son públicas.
    /// </summary>
    /// <param name="host">Nombre o IP.</param>
    /// <param name="resolver">Resolución de nombres (por defecto, el DNS del sistema).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Direcciones públicas del nombre.</returns>
    /// <exception cref="HttpRequestException">Si no resuelve o alguna IP no es pública.</exception>
    public static async Task<IPAddress[]> ResolverPublicasAsync(string host, Func<string, CancellationToken, Task<IPAddress[]>> resolver = null, CancellationToken cancellationToken = default)
    {
        var limpio = host.Trim('[', ']');
        var direcciones = IPAddress.TryParse(limpio, out var ip)
            ? [ip]
            : await (resolver ?? Dns.GetHostAddressesAsync)(limpio, cancellationToken);
        if (direcciones.Length == 0 || direcciones.Any(d => !DireccionesRed.EsPublica(d)))
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message110);
        }

        return direcciones;
    }

    private static async ValueTask<Stream> ConectarAsync(SocketsHttpConnectionContext contexto, CancellationToken cancellationToken)
    {
        var direcciones = await ResolverPublicasAsync(contexto.DnsEndPoint.Host, cancellationToken: cancellationToken);
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(direcciones, contexto.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<string> LeerInicioAsync(HttpContent contenido, int maximo, CancellationToken cancellationToken)
    {
        if (maximo == 0)
        {
            return null;
        }

        await using var flujo = await contenido.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[maximo];
        var leidos = 0;
        int n;
        while (leidos < maximo && (n = await flujo.ReadAsync(buffer.AsMemory(leidos, maximo - leidos), cancellationToken)) > 0)
        {
            leidos += n;
        }

        return Encoding.UTF8.GetString(buffer, 0, leidos);
    }
}