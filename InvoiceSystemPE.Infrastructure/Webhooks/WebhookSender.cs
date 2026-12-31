using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Sockets;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Webhooks;

/// <summary>
/// Envía los webhooks con un <see cref="HttpClient"/> protegido contra SSRF: resuelve el nombre al conectar y solo
/// abre la conexión si todas sus IPs son públicas (así un nombre que apunta a la red interna o un cambio de DNS
/// entre la validación y el envío no sirven), no sigue redirecciones, no usa proxy ni cookies y guarda solo el
/// inicio de la respuesta.
/// </summary>
/// <param name="client">Cliente creado con <see cref="CreateHandler"/>.</param>
/// <param name="options">Tiempo de espera y tamaño de la respuesta.</param>
public sealed class WebhookSender(HttpClient client, IOptions<WebhookOptions> options) : IWebhookSender
{
    /// <summary>
    /// Envía la carga por POST.
    /// </summary>
    /// <param name="url">URL HTTPS del cliente.</param>
    /// <param name="load">JSON del evento.</param>
    /// <param name="headers">Cabeceras propias (evento, entrega y firma).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Código HTTP y el inicio de la respuesta.</returns>
    /// <exception cref="HttpRequestException">Si no se pudo conectar o la dirección no es pública.</exception>
    public async Task<WebhookResponse> SendAsync(string url, string load, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !NetworkAddresses.IsPublicHost(uri.Host))
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message109);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(load, Encoding.UTF8, "application/json")
        };
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        wait.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(options.Value.WaitSeconds, 1, 60)));
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, wait.Token);
        var body = await ReadStartAsync(response.Content, Math.Clamp(options.Value.ResponseBytes, 0, 16384), wait.Token);
        return new WebhookResponse((int)response.StatusCode, body);
    }

    /// <summary>
    /// Manejador HTTP del envío: conexión solo a IPs públicas, sin redirecciones, sin proxy y sin cookies.
    /// </summary>
    /// <returns>Manejador para registrar con <c>ConfigurePrimaryHttpMessageHandler</c>.</returns>
    public static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = ConnectAsync
        };
    }

    /// <summary>
    /// Resuelve el nombre y devuelve sus IPs solo si todas son públicas.
    /// </summary>
    /// <param name="host">Nombre o IP.</param>
    /// <param name="resolve">Resolución de nombres (por defecto, el DNS del sistema).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Direcciones públicas del nombre.</returns>
    /// <exception cref="HttpRequestException">Si no resuelve o alguna IP no es pública.</exception>
    public static async Task<IPAddress[]> ResolvePublicAsync(string host, Func<string, CancellationToken, Task<IPAddress[]>> resolve = null, CancellationToken cancellationToken = default)
    {
        var clean = host.Trim('[', ']');
        var addresses = IPAddress.TryParse(clean, out var ip)
            ? [ip]
            : await (resolve ?? Dns.GetHostAddressesAsync)(clean, cancellationToken);
        if (addresses.Length == 0 || addresses.Any(d => !NetworkAddresses.IsPublic(d)))
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message110);
        }

        return addresses;
    }

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var addresses = await ResolvePublicAsync(context.DnsEndPoint.Host, cancellationToken: cancellationToken);
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<string> ReadStartAsync(HttpContent content, int max, CancellationToken cancellationToken)
    {
        if (max == 0)
        {
            return null;
        }

        await using var flow = await content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[max];
        var readItems = 0;
        int n;
        while (readItems < max && (n = await flow.ReadAsync(buffer.AsMemory(readItems, max - readItems), cancellationToken)) > 0)
        {
            readItems += n;
        }

        return Encoding.UTF8.GetString(buffer, 0, readItems);
    }
}