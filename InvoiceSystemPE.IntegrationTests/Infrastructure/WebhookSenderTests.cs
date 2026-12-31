using InvoiceSystemPE.Infrastructure.Webhooks;
using Microsoft.Extensions.Options;
using System.Net;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// El envío de webhooks no se conecta a direcciones internas, aunque el nombre parezca público, ni sigue redirecciones.
/// </summary>
[TestFixture]
public class WebhookSenderTests
{
    /// <summary>Un nombre que resuelve a una IP interna (DNS rebinding) se rechaza al conectar.</summary>
    [Test]
    public async Task Rejects_a_name_that_resolves_to_one_ip_internal()
    {
        static Task<IPAddress[]> Resolve(string host, CancellationToken ct) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8"), IPAddress.Parse("169.254.169.254") });
        await Assert.ThrowsAsync<HttpRequestException>(() => WebhookSender.ResolvePublicAsync("hooks.ejemplo.pe", Resolve));
    }

    /// <summary>Un nombre con solo IPs públicas se acepta.</summary>
    [Test]
    public async Task Accepts_a_name_with_ips_public()
    {
        static Task<IPAddress[]> Resolve(string host, CancellationToken ct) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8") });

        var addresses = await WebhookSender.ResolvePublicAsync("hooks.ejemplo.pe", Resolve);

        Assert.That(addresses, Has.Length.EqualTo(1));
    }

    /// <summary>El envío real a una IP interna no llega a conectarse.</summary>
    /// <param name="url">URL de destino.</param>
    [TestCase("https://127.0.0.1:9/hook")]
    [TestCase("https://169.254.169.254/latest/meta-data")]
    [TestCase("https://[::1]/hook")]
    [TestCase("http://ejemplo.pe/hook")]
    public async Task Not_sends_to_addresses_internal_nor_without_https(string url)
    {
        using var client = new HttpClient(WebhookSender.CreateHandler());
        var submission = new WebhookSender(client, Options.Create(new WebhookOptions { WaitSeconds = 5 }));
        await Assert.ThrowsAsync<HttpRequestException>(() => submission.SendAsync(url, "{}", new Dictionary<string, string>()));
    }

    /// <summary>El manejador no sigue redirecciones ni usa proxy.</summary>
    [Test]
    public void The_handler_not_follows_redirects()
    {
        using var handler = WebhookSender.CreateHandler();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.AllowAutoRedirect, Is.False);
            Assert.That(handler.UseProxy, Is.False);
            Assert.That(handler.ConnectCallback, Is.Not.Null);
        }
    }
}