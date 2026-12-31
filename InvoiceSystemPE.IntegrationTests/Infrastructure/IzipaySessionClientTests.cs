using InvoiceSystemPE.Infrastructure.Payments;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica el contrato de sesión con transporte simulado, sin conectar a la pasarela.</summary>
[TestFixture]
public sealed class IzipaySessionClientTests
{
    private sealed class FakeTransport : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string Body { get; private set; }
        public string Transaction { get; private set; }
        public bool AmbiguousResponse { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Transaction = request.Headers.GetValues("transactionId").Single();
            Body = await request.Content.ReadAsStringAsync(cancellationToken);
            var json = JsonSerializer.Serialize(new { code = "00", response = new { token = new string('T', 255) } });
            if (AmbiguousResponse)
            {
                json = json.Replace("\"code\":\"00\"", "\"code\":\"500\",\"code\":\"00\"");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>Envía la operación configurada sin tratar la sesión como un pago.</summary>
    [Test]
    public async Task Token_uses_settings_and_valid_the_data()
    {
        var transport = new FakeTransport();
        using var http = new HttpClient(transport);
        var settings = new IzipaySessionOptions { Enabled = true, SessionUrl = "https://proveedor.example.invalid/token", MerchantCode = "comercio", ApiKey = "fake-test-api-key-value", WaitSeconds = 10, MaxResponseBytes = 4096 };
        var client = new IzipaySessionClient(http, Options.Create(settings));

        var token = await client.GenerateAsync("transaccion1", "orden123", 39m);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(token, Has.Length.EqualTo(255));
            Assert.That(transport.Transaction, Is.EqualTo("transaccion1"));
        }
        using var body = JsonDocument.Parse(transport.Body);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(body.RootElement.GetProperty("merchantCode").GetString(), Is.EqualTo("comercio"));
            Assert.That(body.RootElement.GetProperty("orderNumber").GetString(), Is.EqualTo("orden123"));
            Assert.That(body.RootElement.GetProperty("amount").GetString(), Is.EqualTo("39.00"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.GenerateAsync("x", "orden123", 39m));
        settings.Enabled = false;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.GenerateAsync("transaccion1", "orden123", 39m));
        Assert.That(transport.Calls, Is.EqualTo(1));
        settings.Enabled = true;
        transport.AmbiguousResponse = true;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.GenerateAsync("transaccion1", "orden123", 39m));
        transport.AmbiguousResponse = false;
        settings.MaxResponseBytes = 10;
        await Assert.ThrowsAsync<HttpRequestException>(async () => await client.GenerateAsync("transaccion1", "orden123", 39m));
        Assert.That(transport.Calls, Is.EqualTo(3));
    }
}