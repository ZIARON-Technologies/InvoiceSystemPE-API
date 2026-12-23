using InvoiceSystemPE.Infrastructure.Pagos;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica el contrato de sesión con transporte simulado, sin conectar a la pasarela.</summary>
[TestFixture]
public sealed class ClienteSesionIzipayTests
{
    private sealed class TransporteFalso : HttpMessageHandler
    {
        public int Llamadas { get; private set; }
        public string Cuerpo { get; private set; }
        public string Transaccion { get; private set; }
        public bool RespuestaAmbigua { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Llamadas++;
            Transaccion = request.Headers.GetValues("transactionId").Single();
            Cuerpo = await request.Content.ReadAsStringAsync(cancellationToken);
            var json = JsonSerializer.Serialize(new { code = "00", response = new { token = new string('T', 255) } });
            if (RespuestaAmbigua)
            {
                json = json.Replace("\"code\":\"00\"", "\"code\":\"500\",\"code\":\"00\"");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>Envía la operación configurada sin tratar la sesión como un pago.</summary>
    [Test]
    public async Task Token_usa_configuracion_y_valida_los_datos()
    {
        var transporte = new TransporteFalso();
        using var http = new HttpClient(transporte);
        var configuracion = new OpcionesSesionIzipay { Habilitado = true, UrlSesion = "https://proveedor.example.invalid/token", CodigoComercio = "comercio", ClaveApi = "clave-ficticia-de-prueba", SegundosEspera = 10, MaxBytesRespuesta = 4096 };
        var cliente = new ClienteSesionIzipay(http, Options.Create(configuracion));

        var token = await cliente.GenerarAsync("transaccion1", "orden123", 39m);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(token, Has.Length.EqualTo(255));
            Assert.That(transporte.Transaccion, Is.EqualTo("transaccion1"));
        }
        using var cuerpo = JsonDocument.Parse(transporte.Cuerpo);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cuerpo.RootElement.GetProperty("merchantCode").GetString(), Is.EqualTo("comercio"));
            Assert.That(cuerpo.RootElement.GetProperty("orderNumber").GetString(), Is.EqualTo("orden123"));
            Assert.That(cuerpo.RootElement.GetProperty("amount").GetString(), Is.EqualTo("39.00"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.GenerarAsync("x", "orden123", 39m));
        configuracion.Habilitado = false;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.GenerarAsync("transaccion1", "orden123", 39m));
        Assert.That(transporte.Llamadas, Is.EqualTo(1));
        configuracion.Habilitado = true;
        transporte.RespuestaAmbigua = true;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.GenerarAsync("transaccion1", "orden123", 39m));
        transporte.RespuestaAmbigua = false;
        configuracion.MaxBytesRespuesta = 10;
        await Assert.ThrowsAsync<HttpRequestException>(async () => await cliente.GenerarAsync("transaccion1", "orden123", 39m));
        Assert.That(transporte.Llamadas, Is.EqualTo(3));
    }
}