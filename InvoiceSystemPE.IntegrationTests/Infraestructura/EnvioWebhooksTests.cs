using InvoiceSystemPE.Infrastructure.Webhooks;
using Microsoft.Extensions.Options;
using System.Net;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// El envío de webhooks no se conecta a direcciones internas, aunque el nombre parezca público, ni sigue redirecciones.
/// </summary>
[TestFixture]
public class EnvioWebhooksTests
{
    /// <summary>Un nombre que resuelve a una IP interna (DNS rebinding) se rechaza al conectar.</summary>
    [Test]
    public async Task Rechaza_un_nombre_que_resuelve_a_una_ip_interna()
    {
        static Task<IPAddress[]> Resolver(string host, CancellationToken ct) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8"), IPAddress.Parse("169.254.169.254") });
        await Assert.ThrowsAsync<HttpRequestException>(() => EnvioWebhooks.ResolverPublicasAsync("hooks.ejemplo.pe", Resolver));
    }

    /// <summary>Un nombre con solo IPs públicas se acepta.</summary>
    [Test]
    public async Task Acepta_un_nombre_con_ips_publicas()
    {
        static Task<IPAddress[]> Resolver(string host, CancellationToken ct) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8") });

        var direcciones = await EnvioWebhooks.ResolverPublicasAsync("hooks.ejemplo.pe", Resolver);

        Assert.That(direcciones, Has.Length.EqualTo(1));
    }

    /// <summary>El envío real a una IP interna no llega a conectarse.</summary>
    /// <param name="url">URL de destino.</param>
    [TestCase("https://127.0.0.1:9/hook")]
    [TestCase("https://169.254.169.254/latest/meta-data")]
    [TestCase("https://[::1]/hook")]
    [TestCase("http://ejemplo.pe/hook")]
    public async Task No_envia_a_direcciones_internas_ni_sin_https(string url)
    {
        using var cliente = new HttpClient(EnvioWebhooks.CrearManejador());
        var envio = new EnvioWebhooks(cliente, Options.Create(new OpcionesWebhooks { SegundosEspera = 5 }));
        await Assert.ThrowsAsync<HttpRequestException>(() => envio.EnviarAsync(url, "{}", new Dictionary<string, string>()));
    }

    /// <summary>El manejador no sigue redirecciones ni usa proxy.</summary>
    [Test]
    public void El_manejador_no_sigue_redirecciones()
    {
        using var manejador = EnvioWebhooks.CrearManejador();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(manejador.AllowAutoRedirect, Is.False);
            Assert.That(manejador.UseProxy, Is.False);
            Assert.That(manejador.ConnectCallback, Is.Not.Null);
        }
    }
}