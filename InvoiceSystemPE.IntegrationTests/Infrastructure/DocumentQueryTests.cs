using InvoiceSystemPE.Infrastructure.DocumentQuery;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Lectura de las respuestas del servicio de consulta de RUC y DNI (sin conectarse a internet).
/// </summary>
[TestFixture]
public class DocumentQueryTests
{
    private sealed class FakeServer(HttpStatusCode status, string body) : HttpMessageHandler
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public int Calls { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public HttpRequestMessage Last { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="request">Valor de entrada 'request'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Last = request;

            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <param name="status">Valor de entrada 'status'.</param>
    /// <param name="body">Valor de entrada 'body'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (DecolectaDocumentQuery Query, FakeServer Server) Create(string token, HttpStatusCode status = HttpStatusCode.OK, string body = "{}")
    {
        var server = new FakeServer(status, body);
        var query = new DecolectaDocumentQuery(new HttpClient(server), Options.Create(new DocumentQueryOptions { Token = token, UrlBase = "https://api.decolecta.com/", BasicRucPath = "v1/sunat/ruc", DniPath = "v1/reniec/dni", WaitSeconds = 10, CacheHours = 1 }),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<DecolectaDocumentQuery>.Instance);

        return (query, server);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Reads_the_ruc_in_format_snake_case_and_camel_case()
    {
        const string newItem = """{"razon_social":"EMPRESA PRUEBA S.A.C.","numero_documento":"20600012348","estado":"ACTIVO","condicion":"HABIDO","direccion":"AV. LIMA 123"}""";
        const string previous = """{"razonSocial":"EMPRESA PRUEBA S.A.C.","direccion":"-"}""";

        var a = DecolectaDocumentQuery.Read(newItem, "6");
        var b = DecolectaDocumentQuery.Read(previous, "6");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(a, Is.EqualTo(new InvoiceSystemPE.Domain.Models.DocumentData("EMPRESA PRUEBA S.A.C.", "AV. LIMA 123", "ACTIVO", "HABIDO")));
            Assert.That(b.Name, Is.EqualTo("EMPRESA PRUEBA S.A.C."));
            Assert.That(b.Address, Is.Null, "Un guion no es una dirección.");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Reads_the_dni_complete_or_by_parts()
    {
        const string complete = """{"full_name":"QUISPE ROJAS ANA","document_number":"45678912"}""";
        const string parts = """{"first_name":"ANA","first_last_name":"QUISPE","second_last_name":"ROJAS"}""";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(DecolectaDocumentQuery.Read(complete, "1").Name, Is.EqualTo("QUISPE ROJAS ANA"));
            Assert.That(DecolectaDocumentQuery.Read(parts, "1").Name, Is.EqualTo("ANA QUISPE ROJAS"));
            Assert.That(DecolectaDocumentQuery.Read("{}", "1"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Without_token_not_query_and_with_token_remembers_the_response()
    {
        var (withoutToken, serverWithoutToken) = Create(null);
        var (withToken, server) = Create("test-token", body: """{"razon_social":"EMPRESA PRUEBA S.A.C."}""");

        var nothing = await withoutToken.QueryAsync("6", "20600012348");
        var first = await withToken.QueryAsync("6", "20600012348");
        var second = await withToken.QueryAsync("6", "20600012348");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nothing, Is.Null);
            Assert.That(serverWithoutToken.Calls, Is.Zero);
            Assert.That(first.Name, Is.EqualTo("EMPRESA PRUEBA S.A.C."));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(server.Calls, Is.EqualTo(1), "La segunda vez sale de la memoria.");
            Assert.That(server.Last.RequestUri.ToString(), Is.EqualTo("https://api.decolecta.com/v1/sunat/ruc?numero=20600012348"));
            Assert.That(server.Last.Headers.Authorization?.ToString(), Is.EqualTo("Bearer test-token"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task A_error_of_service_not_breaks_nothing()
    {
        var (query, _) = Create("token", HttpStatusCode.TooManyRequests, "límite");
        var (notExists, _) = Create("token", HttpStatusCode.NotFound, "{}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await query.QueryAsync("6", "20600012348"), Is.Null);
            Assert.That(await notExists.QueryAsync("1", "45678912"), Is.Null);
            Assert.That(await query.QueryAsync("4", "ABC123"), Is.Null, "Carné y pasaporte no se consultan.");
        }
    }
}