using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using InvoiceSystemPE.UnitTests.Seed;

namespace InvoiceSystemPE.UnitTests.Submission;

/// <summary>
/// El envío completo con un servidor SOAP simulado (no se conecta a SUNAT).
/// </summary>
[TestFixture]
public class SunatServiceTests
{
    private const string UrlBeta = "https://sunat-pruebas.local/billService";
    private const string ProductionUrl = "https://sunat-produccion.local/billService";

    /// <summary>
    /// Almacena el estado asociado a Documento.
    /// </summary>
    private static readonly SignedDocument Document = new("20123456789-01-F001-1", Encoding.UTF8.GetBytes("<Invoice/>"), "hash");

    /// <summary>
    /// Almacena el estado asociado a Credenciales.
    /// </summary>
    private static readonly SunatCredentials Credentials = new("MODDATOS", "MODDATOS", null);

    /// <summary>
    /// Servidor simulado: guarda la última petición y responde lo que la prueba indique.
    /// </summary>
    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public HttpRequestMessage Request { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public string Body { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="request">Datos enviados en la solicitud.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content.ReadAsStringAsync(cancellationToken);

            return respond(request);
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="respond">Valor de entrada 'respond'.</param>
    /// <param name="seconds">Valor de entrada 'seconds'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (SunatService Service, FakeServer Server) Create(Func<HttpRequestMessage, HttpResponseMessage> respond, int seconds = 60)
    {
        var server = new FakeServer(respond);
        var options = Options.Create(new SunatOptions { WaitSeconds = seconds, UrlBeta = UrlBeta, ProductionUrl = ProductionUrl });
        var client = new SunatSoapClient(new HttpClient(server), options, NullLogger<SunatSoapClient>.Instance);

        return (new SunatService(client, new SeedResponseCodes(), options, NullLogger<SunatService>.Instance), server);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="body">Valor de entrada 'body'.</param>
    /// <param name="status">Valor de entrada 'status'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static HttpResponseMessage Xml(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "text/xml")
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Accepted_saves_the_cdr_and_sends_to_beta_with_the_user_ruc_more_sol()
    {
        var cdr = TestData.CdrEnZip(TestData.Cdr(0, "La Factura numero F001-1, ha sido aceptada"));
        var (service, server) = Create(_ => Xml(TestData.BillSendResponse(cdr)));

        var response = await service.SendDocumentAsync(TestData.Company(), Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Result, Is.EqualTo(SubmissionResult.Accepted));
            Assert.That(response.Code, Is.EqualTo("0"));
            Assert.That(response.Cdr, Is.Not.Null);
            Assert.That(server.Request.RequestUri.ToString(), Is.EqualTo(UrlBeta));
            Assert.That(server.Request.Headers.GetValues("SOAPAction").Single(), Is.EqualTo("\"urn:sendBill\""));
            Assert.That(server.Body, Does.Contain("<wsse:Username>20123456789MODDATOS</wsse:Username>"));
            Assert.That(server.Body, Does.Contain("<fileName>20123456789-01-F001-1.zip</fileName>"));
        }

        // El ZIP enviado contiene el XML con el mismo nombre.
        var base64 = server.Body.Split("<contentFile>")[1].Split("</contentFile>")[0];
        Assert.That(ZipFile.ExtractXml(Convert.FromBase64String(base64)).Value.Name, Is.EqualTo("20123456789-01-F001-1.xml"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task With_observations_remains_accepted_with_observations()
    {
        var cdr = TestData.CdrEnZip(TestData.Cdr(0, "La Factura numero F001-1, ha sido aceptada", "4252 - Observación de prueba"));
        var (service, _) = Create(_ => Xml(TestData.BillSendResponse(cdr)));

        var response = await service.SendDocumentAsync(TestData.Company(), Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Result, Is.EqualTo(SubmissionResult.AcceptedWithObservations));
            Assert.That(response.Observations.Single().Code, Is.EqualTo("4252"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task A_cdr_of_rejection_remains_rejected()
    {
        var cdr = TestData.CdrEnZip(TestData.Cdr(2800, "El dato ingresado en el tipo de documento de identidad del receptor no esta permitido."));
        var (service, _) = Create(_ => Xml(TestData.BillSendResponse(cdr)));

        var response = await service.SendDocumentAsync(TestData.Company(), Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Result, Is.EqualTo(SubmissionResult.Rejected));
            Assert.That(response.Code, Is.EqualTo("2800"));
            Assert.That(response.Message, Does.Contain("factura, el cliente debe tener RUC"));
            Assert.That(response.Cdr, Is.Not.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task One_failure_of_credentials_not_retries_and_one_of_rejection_remains_rejected()
    {
        var (credentials, _) = Create(_ => Xml(TestData.Failure("soap-env:Client.0102", "Usuario o contrasena incorrectos"), HttpStatusCode.InternalServerError));
        var (rejection, _) = Create(_ => Xml(TestData.Failure("soap-env:Client.3244", "Debe consignar la informacion del tipo de transaccion"), HttpStatusCode.InternalServerError));

        var withoutAccess = await credentials.SendDocumentAsync(TestData.Company(), Document, Credentials);
        var rejected = await rejection.SendDocumentAsync(TestData.Company(), Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutAccess.Result, Is.EqualTo(SubmissionResult.NotReceived));
            Assert.That(withoutAccess.Message, Does.Contain("clave SOL"));
            Assert.That(rejected.Result, Is.EqualTo(SubmissionResult.Rejected));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Without_connection_or_without_response_is_a_error_temporary()
    {
        var (down, _) = Create(_ => throw new HttpRequestException("No such host is known."));
        var (html, _) = Create(_ => Xml("<html>503</html>", HttpStatusCode.ServiceUnavailable));

        var withoutConnection = await down.SendDocumentAsync(TestData.Company(), Document, Credentials);
        var withoutService = await html.SendDocumentAsync(TestData.Company(), Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutConnection.Result, Is.EqualTo(SubmissionResult.TemporaryError));
            Assert.That(withoutConnection.SunatMessage, Does.Contain("No such host"));
            Assert.That(withoutService.Result, Is.EqualTo(SubmissionResult.TemporaryError));
            Assert.That(withoutService.SunatMessage, Does.Contain("HTTP 503"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task In_production_uses_the_service_of_production_and_by_ose_requires_its_address()
    {
        var cdr = TestData.CdrEnZip(TestData.Cdr(0, "ok"));
        var (service, server) = Create(_ => Xml(TestData.BillSendResponse(cdr)));
        var production = TestData.Company();
        production.Environment = SunatEnvironment.Production;
        var ose = TestData.Company();
        ose.SubmissionMode = SubmissionMode.Ose;

        await service.SendDocumentAsync(production, Document, Credentials);
        var withoutOse = await service.SendDocumentAsync(ose, Document, Credentials);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(server.Request.RequestUri.ToString(), Is.EqualTo(ProductionUrl));
            Assert.That(withoutOse.Result, Is.EqualTo(SubmissionResult.NotReceived));
        }
    }

    /// <summary>
    /// Códigos de retorno leídos de la semilla, en lugar de la tabla, para las pruebas sin base de datos.
    /// </summary>
    private sealed class SeedResponseCodes : ISunatResponseCodeRepository
    {
        /// <summary>
        /// Busca la descripción del código en la semilla.
        /// </summary>
        /// <param name="code">Código normalizado de cuatro dígitos.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>La descripción, o <c>null</c> si no está.</returns>
        public Task<string> GetDescriptionAsync(string code, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(code is not null && SeedData.ResponseCodes.TryGetValue(code, out var description) ? description : null);
        }
    }
}