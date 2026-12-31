using InvoiceSystemPE.Infrastructure.Observability;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Comprobación de los servicios externos (sin conectarse a internet): qué se consulta, cómo se interpreta la respuesta
/// y que el resultado se reutiliza desde la caché.
/// </summary>
[TestFixture]
public class ExternalServiceCheckerTests
{
    /// <summary>Servidor falso: responde 503 a SUNAT producción, falla la conexión con Culqi y responde 200 al resto.</summary>
    private sealed class FakeServer : HttpMessageHandler
    {
        /// <summary>Direcciones consultadas, en el orden en que llegaron.</summary>
        public List<string> Queries { get; } = [];

        /// <summary>Responde según la dirección consultada.</summary>
        /// <param name="request">Petición recibida.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>La respuesta simulada.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri.ToString();
            lock (Queries)
            {
                Queries.Add(url);
            }

            if (url.Contains("culqi", StringComparison.Ordinal))
            {
                throw new HttpRequestException("Sin conexión.");
            }

            var status = url.Contains("e-factura", StringComparison.Ordinal) ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }

    /// <summary>Fábrica de clientes HTTP que usa el servidor falso.</summary>
    private sealed class FakeFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        /// <summary>Crea un cliente que no libera el manejador compartido.</summary>
        /// <param name="name">Nombre del cliente.</param>
        /// <returns>El cliente.</returns>
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(handler, disposeHandler: false);
        }
    }

    /// <summary>Crea el verificador con la configuración indicada.</summary>
    /// <param name="server">Servidor falso.</param>
    /// <param name="values">Configuración.</param>
    /// <returns>El verificador.</returns>
    private static ExternalServiceChecker Create(FakeServer server, Dictionary<string, string> values)
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new ExternalServiceChecker(new FakeFactory(server), new MemoryCache(new MemoryCacheOptions()), settings, TimeProvider.System, NullLogger<ExternalServiceChecker>.Instance);
    }

    /// <summary>
    /// SUNAT, Culqi y la consulta de documentos activos; Izipay apagado pero con dirección; el correo por Azure con
    /// cadena de conexión (sin endpoint suelto).
    /// </summary>
    private static Dictionary<string, string> Settings()
    {
        return new Dictionary<string, string>
        {
            ["Sunat:UrlBeta"] = "https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService",
            ["Sunat:ProductionUrl"] = "https://e-factura.sunat.gob.pe/ol-ti-itcpfegem/billService",
            ["Sunat:Gre:ServiceUrl"] = "https://api-cpe.sunat.gob.pe",
            ["Payments:Izipay:Enabled"] = "false",
            ["Payments:Izipay:SessionUrl"] = "https://sandbox-api-pw.izipay.pe/security/v1/Token/Generate",
            ["Payments:Culqi:Enabled"] = "true",
            ["Payments:Culqi:UrlBase"] = "https://api.culqi.com/",
            ["Email:Transport"] = "Azure",
            ["Email:Azure:ConnectionString"] = "endpoint=https://acs-prueba.communication.azure.com/;accesskey=test-password",
            ["DocumentQuery:UrlBase"] = "https://api.decolecta.com/",
            ["DocumentQuery:Token"] = "test-token"
        };
    }

    /// <summary>
    /// Cada servicio queda OK o UNAVAILABLE (5xx o sin conexión), con <c>habilitado</c> según su uso en el ambiente;
    /// NOT_CONFIGURED solo si no tiene dirección. A SUNAT se le pide el WSDL y al resto solo su raíz, sin credenciales.
    /// </summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Reports_the_status_of_each_service_without_touch_operations()
    {
        var server = new FakeServer();
        var result = await Create(server, Settings()).VerifyAsync();
        var statuses = result.Services.ToDictionary(s => s.Name, s => s.Status);
        var enabledItems = result.Services.ToDictionary(s => s.Name, s => s.Enabled);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Services.Select(s => s.Name), Is.EqualTo(["sunatBeta", "productionSunat", "sunatGre", "izipay", "culqi", "email", "documentQuery"]));
            Assert.That(statuses["sunatBeta"], Is.EqualTo(CheckedExternalService.Available));
            Assert.That(statuses["productionSunat"], Is.EqualTo(CheckedExternalService.NotAvailable));
            Assert.That(statuses["sunatGre"], Is.EqualTo(CheckedExternalService.Available));
            Assert.That(statuses["izipay"], Is.EqualTo(CheckedExternalService.Available), "Apagado, pero con dirección: se comprueba.");
            Assert.That(enabledItems["izipay"], Is.False);
            Assert.That(statuses["culqi"], Is.EqualTo(CheckedExternalService.NotAvailable));
            Assert.That(enabledItems["culqi"], Is.True);
            Assert.That(statuses["email"], Is.EqualTo(CheckedExternalService.Available));
            Assert.That(enabledItems["email"], Is.True);
            Assert.That(statuses["documentQuery"], Is.EqualTo(CheckedExternalService.Available));
            Assert.That(server.Queries, Does.Contain("https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService?wsdl"));
            Assert.That(server.Queries, Does.Contain("https://api.decolecta.com/"));
            Assert.That(server.Queries, Does.Contain("https://acs-prueba.communication.azure.com/"), "Del correo solo se toma la dirección.");
            Assert.That(server.Queries.Any(url => url.Contains("test-password", StringComparison.Ordinal)), Is.False, "La clave de acceso nunca se envía.");
        }
    }

    /// <summary>Dentro del minuto de caché no se vuelve a consultar a los proveedores.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Reuses_the_check_from_the_cache()
    {
        var server = new FakeServer();
        var checker = Create(server, Settings());

        var first = await checker.VerifyAsync();
        var queries = server.Queries.Count;
        var second = await checker.VerifyAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(server.Queries, Has.Count.EqualTo(queries));
            Assert.That(second.VerifiedUtc, Is.EqualTo(first.VerifiedUtc));
        }
    }
}