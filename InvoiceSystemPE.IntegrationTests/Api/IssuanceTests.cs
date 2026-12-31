using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Sunat.Signing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.Seed;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Emisión de punta a punta con la API en memoria: series, factura y boleta firmadas, numeración, idempotencia,
/// errores de envío, reenvío, descargas y el camino del Worker. SUNAT se simula con <see cref="FakeSunat"/>; el
/// resto (cálculo, validación con los catálogos cargados, firma con certificado de prueba y archivos) es el real.
/// Las pruebas comparten la empresa y la numeración de las series, así que corren en cadena con
/// <see cref="DependsOnTestAttribute"/> (<c>AllowFailure</c>: si una falla, las siguientes igual se ejecutan).
/// </summary>
[TestFixture]
public class IssuanceTests
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Password = "Factura2027";

    /// <summary>
    /// Define el valor constante CustomerRuc.
    /// </summary>
    private const string CustomerRuc = "20131312955";

    /// <summary>
    /// Series que deja creadas la primera prueba, en el orden en que se listan.
    /// </summary>
    private static readonly string[] CreatedSeries = ["F001", "B001"];

    /// <summary>
    /// Resultado esperado al buscar la segunda factura por su número.
    /// </summary>
    private static readonly string[] SearchResult = ["F001-00000002"];

    /// <summary>
    /// Almacena el estado asociado a _factory.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory = null;

    /// <summary>
    /// Almacena el estado asociado a _carpeta.
    /// </summary>
    private string _folder = null;

    /// <summary>
    /// Almacena el estado asociado a _sunat.
    /// </summary>
    private FakeSunat _sunat = null;

    /// <summary>
    /// Almacena el estado asociado a _cliente.
    /// </summary>
    private HttpClient _client = null;

    /// <summary>
    /// SUNAT simulado: responde lo que indique la prueba (por defecto, aceptado con su CDR).
    /// </summary>
    private sealed class FakeSunat : ISunatService
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public Func<SignedDocument, SunatResponse> Respond { get; set; } = Accepted;

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public List<string> Sent { get; } = [];

        /// <summary>
        /// Parte pública del certificado con el que se firmó el último comprobante enviado (para verificar su firma).
        /// </summary>
        public X509Certificate2 LastCertificate { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="document">Valor de entrada 'document'.</param>
        /// <returns>El resultado de la operación.</returns>
        public static SunatResponse Accepted(SignedDocument document)
        {
            return new(SubmissionResult.Accepted, "0", "SUNAT aceptó el comprobante. Ya es válido y puedes entregarlo a tu cliente.", $"La Factura numero {document.FileName}, ha sido aceptada", [], TestCdr(document.FileName), 120);
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="company">Valor de entrada 'company'.</param>
        /// <param name="document">Valor de entrada 'document'.</param>
        /// <param name="credentials">Valor de entrada 'credentials'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatResponse> SendDocumentAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(credentials.SolUser, Is.EqualTo("MODDATOS"), "En beta se usa el usuario de prueba de SUNAT.");
                Assert.That(XmlSigner.IsValidSignature(document.Xml, credentials.Certificate), Is.True, "Se envía el XML firmado.");
            }

            // Copia de la parte pública: el certificado de las credenciales se libera al terminar el envío.
            LastCertificate = X509CertificateLoader.LoadCertificate(credentials.Certificate.RawData);
            Sent.Add(document.FileName);

            return Task.FromResult(Respond(document));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="company">Valor de entrada 'company'.</param>
        /// <param name="document">Valor de entrada 'document'.</param>
        /// <param name="credentials">Valor de entrada 'credentials'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatBatchResponse> SendBatchAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new SunatBatchResponse(SubmissionResult.Accepted, "TICKET-PRUEBA", "0", "SUNAT recibió el lote.", null, 1));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="company">Valor de entrada 'company'.</param>
        /// <param name="ticket">Valor de entrada 'ticket'.</param>
        /// <param name="credentials">Valor de entrada 'credentials'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatBatchResponse> QueryTicketAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new SunatBatchResponse(SubmissionResult.Accepted, ticket, "0", "SUNAT aceptó el lote.", null, 1));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="company">Valor de entrada 'company'.</param>
        /// <param name="document">Valor de entrada 'document'.</param>
        /// <param name="credentials">Valor de entrada 'credentials'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatResponse> QueryCdrAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Accepted(document));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="name">Valor de entrada 'name'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static byte[] TestCdr(string name)
        {
            using var memory = new MemoryStream();
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
            {
                using var flow = zip.CreateEntry($"R-{name}.xml").Open();
                flow.Write("<ApplicationResponse/>"u8);
            }

            return memory.ToArray();
        }
    }

    /// <summary>
    /// Padrón simulado: solo conoce un RUC (dado de baja, para ver el aviso) y un DNI.
    /// </summary>
    private sealed class FakeRegistry : IDocumentQuery
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="documentType">Valor de entrada 'documentType'.</param>
        /// <param name="number">Valor de entrada 'number'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<DocumentData> QueryAsync(string documentType, string number, CancellationToken cancellationToken = default)
        {
            return Task.FromResult((documentType, number) switch
            {
                ("6", "20600012348") => new DocumentData("DISTRIBUIDORA ANDINA S.A.C.", "AV. AREQUIPA 100 LIMA", "BAJA DE OFICIO", "HABIDO"),
                ("1", "45678912") => new DocumentData("ANA QUISPE ROJAS", null, null, null),
                _ => (DocumentData)null
            });
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [OneTimeSetUp]
    public async Task SetUp()
    {
        var dataBase = $"emision-{Guid.NewGuid()}";
        _folder = Path.Combine(Path.GetTempPath(), $"isp-archivos-{Guid.NewGuid():N}");
        _sunat = new FakeSunat();
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Storage:LocalPath", _folder);
            // Credenciales ficticias exclusivas de la prueba: CI no depende de user-secrets ni de datos reales.
            builder.UseSetting("Sunat:Beta:SolUser", "MODDATOS");
            builder.UseSetting("Sunat:Beta:SolPassword", "MODDATOS");
            // Estas pruebas hacen muchas peticiones seguidas con el mismo usuario: se suben los límites.
            builder.UseSetting("RateLimit:GeneralRequestsPerWindow", "10000");
            builder.UseSetting("RateLimit:IssuanceOperationsPerWindow", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
                services.RemoveAll<ISunatService>();
                services.AddSingleton<ISunatService>(_sunat);
                services.RemoveAll<IDocumentQuery>();
                services.AddSingleton<IDocumentQuery, FakeRegistry>();
            });
        });

        // Catálogos reales (el validador consulta los catálogos 07 y 51) y ubigeos.
        using (var scope = _factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var db = services.GetRequiredService<AppDbContext>();
            db.Plans.Add(new SubscriptionPlan { Id = 1, Code = "TRIAL", Name = "Prueba", Description = "Plan de pruebas.", MaxCompanies = 1, MaxUsers = 2, MaxMonthlyDocuments = 50, AllowsApi = true });
            await db.SaveChangesAsync();
            await SeedLoader.LoadCatalogsAsync(db);
        }

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await _client.PostAsJsonAsync("/api/auth/sign-up", new
        {
            names = "Rosa",
            paternalSurname = "Torres",
            maternalSurname = "Prado",
            email = "rosa@emision.pe",
            password = Password
        });
        var session = await Json(await _client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "rosa@emision.pe",
            password = Password
        }));
        WithToken(session);
        var company = await Json(await _client.PostAsJsonAsync("/api/companies", new
        {
            ruc = "20131312955",
            legalName = "Pollería El Buen Sabor S.A.C.",
            address = "Av. Larco 123",
            ubigeo = "150122"
        }));
        WithToken(await Json(await _client.PostAsJsonAsync("/api/auth/company", new
        {
            publicId = company.GetProperty("publicId").GetGuid()
        })));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [SetUp]
    public void RestartSunat()
    {
        _sunat.Respond = FakeSunat.Accepted;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        return content.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && content.TryGetProperty("value", out var value)
            ? value
            : content;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static JsonElement Errors(JsonElement response)
    {
        return response.TryGetProperty("metadata", out var metadata)
        ? metadata
        : response.GetProperty("errors");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="session">Valor de entrada 'session'.</param>
    private void WithToken(JsonElement session)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task CreateSeriesMissingIfAsync(string type, string code)
    {
        var series = await Json(await _client.GetAsync($"/api/series?documentType={type}"));
        if (series.EnumerateArray().All(s => s.GetProperty("code").GetString() != code))
        {
            Assert.That((await _client.PostAsJsonAsync("/api/series", new
            {
                documentType = type,
                code
            })).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idempotencyKey">Clave de idempotencia (opcional).</param>
    /// <param name="sendNow">Valor de entrada 'sendNow'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static object Invoice(string idempotencyKey = null, bool sendNow = true)
    {
        return new
        {
            documentType = "01",
            series = "F001",
            customer = new
            {
                documentType = "6",
                documentNumber = CustomerRuc,
                name = "Cliente Uno S.A.C."
            },
            items = new[] { new { description = "Pollo a la brasa", quantity = 2, unitPrice = 59.00 } },
            idempotencyKey,
            sendNow
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<JsonElement> IssueAsync(object data, HttpStatusCode expected = HttpStatusCode.Created)
    {
        var response = await _client.PostAsJsonAsync("/api/documents", data);
        var body = await Json(response);
        Assert.That(response.StatusCode, Is.EqualTo(expected), body.ToString());

        return body;
    }

    /// <summary>
    /// Un ítem nuevo crea su producto (con código automático) y las siguientes ventas lo reutilizan: la lista de
    /// productos muestra cuántas veces se vendió.
    /// </summary>
    [Test]
    public async Task Issue_creates_the_product_of_item_and_it_reuses()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var description = $"Combo familiar {Guid.NewGuid():N}"[..24];
        object Sale() => new
        {
            documentType = "01",
            series = "F001",
            customer = new { documentType = "6", documentNumber = CustomerRuc, name = "Cliente Uno S.A.C." },
            items = new[] { new { description, quantity = 1, unitPrice = 59.00 } },
            sendNow = false
        };
        await IssueAsync(Sale());
        await IssueAsync(Sale());

        var products = await Json(await _client.GetAsync($"/api/products?search={Uri.EscapeDataString(description)}"));
        var product = products.GetProperty("items").EnumerateArray().Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(product.GetProperty("code").GetString(), Does.StartWith("PRD-"));
            Assert.That(product.GetProperty("unitPrice").GetDecimal(), Is.EqualTo(59m));
            Assert.That(product.GetProperty("sales").GetInt32(), Is.EqualTo(2));
        }
    }

    /// <summary>
    /// Las notas de crédito no superan el saldo de la factura; con una nota vigente no se ofrece la baja, y una nota de
    /// crédito por anulación de la operación cierra la factura: ni baja ni más notas.
    /// </summary>
    [Test]
    public async Task The_notes_respect_the_balance_and_the_voiding_total_closes_the_invoice()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        await CreateSeriesMissingIfAsync("07", "FC01");
        await CreateSeriesMissingIfAsync("08", "FD01");
        var invoice = await IssueAsync(Invoice());
        var id = invoice.GetProperty("publicId").GetGuid();
        object Note(string type, string series, string reason, double amount) => new
        {
            documentType = type,
            series,
            note = new { publicIdModifiedDocument = id, reasonCode = reason, support = "PRUEBA DE NOTAS" },
            items = new[] { new { description = "Ajuste", quantity = 1, unitPrice = amount } }
        };

        await IssueAsync(Note("07", "FC01", "04", 59.00));
        var exceeds = await IssueAsync(Note("07", "FC01", "04", 70.00), HttpStatusCode.BadRequest);
        var withNote = await Json(await _client.GetAsync($"/api/documents/{id}"));
        await IssueAsync(Note("07", "FC01", "01", 59.00));
        var voided = await Json(await _client.GetAsync($"/api/documents/{id}"));
        var debit = await IssueAsync(Note("08", "FD01", "01", 10.00), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exceeds.ToString(), Does.Contain("supera el saldo"));
            Assert.That(withNote.GetProperty("actions").GetProperty("canVoid").GetBoolean(), Is.False);
            Assert.That(withNote.GetProperty("actions").GetProperty("creditNoteBalance").GetDecimal(), Is.EqualTo(59m));
            Assert.That(voided.GetProperty("actions").GetProperty("canIssueCreditNote").GetBoolean(), Is.False);
            Assert.That(voided.GetProperty("actions").GetProperty("canIssueDebitNote").GetBoolean(), Is.False);
            Assert.That(debit.ToString(), Does.Contain("anulado con una nota de crédito"));
        }
    }

    /// <summary>
    /// Descuento por ítem en importe con IGV: el total baja exactamente lo descontado, el detalle muestra el precio de
    /// lista y el descuento, y un descuento igual al importe del ítem se rechaza en su campo.
    /// </summary>
    [Test]
    public async Task The_discount_by_amount_voiding_the_total_and_sample_in_the_detail()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        static object Sale(double discount) => new
        {
            documentType = "01",
            series = "F001",
            customer = new { documentType = "6", documentNumber = CustomerRuc, name = "Cliente Uno S.A.C." },
            items = new[] { new { description = "Pollo a la brasa", quantity = 2, unitPrice = 59.00, amountDiscount = discount } },
            sendNow = false
        };

        var issued = await IssueAsync(Sale(18.00));
        var invalid = await IssueAsync(Sale(118.00), HttpStatusCode.BadRequest);
        var item = issued.GetProperty("items")[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(issued.GetProperty("total").GetDecimal(), Is.EqualTo(100.00m));
            Assert.That(item.GetProperty("listPrice").GetDecimal(), Is.EqualTo(59.00m));
            Assert.That(item.GetProperty("discountWithIgv").GetDecimal(), Is.EqualTo(18.00m));
            Assert.That(invalid.ToString(), Does.Contain("items[0].amountDiscount"));
        }
    }

    /// <summary>El logo se guarda solo si es PNG o JPG, se puede consultar y quitar.</summary>
    [Test]
    public async Task Logo_of_the_company_valid_saves_and_removes()
    {
        // PNG de 1 × 1 píxel.
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        var invalid = await _client.PutAsJsonAsync("/api/companies/current/logo", new { base64Content = Convert.ToBase64String("no es imagen"u8.ToArray()) });
        var saved = await _client.PutAsJsonAsync("/api/companies/current/logo", new { base64Content = Png });
        var queried = await Json(await _client.GetAsync("/api/companies/current/logo"));
        var removed = await _client.DeleteAsync("/api/companies/current/logo");
        var withoutLogo = await Json(await _client.GetAsync("/api/companies/current/logo"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(queried.GetProperty("contentType").GetString(), Is.EqualTo("image/png"));
            Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(withoutLogo.GetProperty("base64Content").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>La validación JSON devuelve la ruta y el código del campo anidado inválido.</summary>
    [Test]
    public async Task Validation_json_identifies_quantity_nested()
    {
        var response = await _client.PostAsJsonAsync("/api/documents", new
        {
            documentType = "01",
            series = "F001",
            items = new[] { new { description = "Producto", quantity = "invalid", unitPrice = 10 } }
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = body.GetProperty("metadata");
        var codes = body.GetProperty("messageCodes");
        var field = errors.EnumerateObject().Single(e => e.Name.Contains("quantity", StringComparison.OrdinalIgnoreCase)).Name;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(field, Is.EqualTo("$.items[0].quantity").IgnoreCase);
            Assert.That(errors.GetProperty(field)[0].GetString(), Is.Not.Empty);
            Assert.That(codes.GetProperty(field)[0].GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseCodes.Messages.Error.InvalidFieldValue));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task The_series_create_and_validate()
    {
        var withoutSeries = await IssueAsync(Invoice(), HttpStatusCode.BadRequest);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errors(withoutSeries).GetProperty("series")[0].GetString(), Does.Contain("Créala en Configuración > Series"));
            Assert.That(withoutSeries.GetProperty("messageCodes").GetProperty("series")[0].GetString(), Is.EqualTo("Dynamic.SeriesNotConfigured"));
        }

        var bad = await _client.PostAsJsonAsync("/api/series", new
        {
            documentType = "01",
            code = "B001"
        });
        var jsonBad = await Json(bad);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errors(jsonBad).GetProperty("code")[0].GetString(), Does.Contain("empieza con F"));
            Assert.That(jsonBad.GetProperty("messageCodes").GetProperty("code")[0].GetString(), Is.EqualTo("SeriesLabels.Message009"));

            Assert.That((await _client.PostAsJsonAsync("/api/series", new
            {
                documentType = "01",
                code = "f001"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That((await _client.PostAsJsonAsync("/api/series", new
            {
                documentType = "01",
                code = "F001"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            var receipt = await Json(await _client.PostAsJsonAsync("/api/series", new
            {
                documentType = "03",
                code = "B001",
                lastNumber = 120
            }));
            Assert.That(receipt.GetProperty("numberNext").GetInt32(), Is.EqualTo(121), "Continúa la numeración de otro sistema.");
        }

        var series = await Json(await _client.GetAsync("/api/series"));
        Assert.That(series.EnumerateArray().Select(s => s.GetProperty("code").GetString()), Is.EqualTo(CreatedSeries));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_series_create_and_validate), AllowFailure = true)]
    public async Task The_invoice_numbers_signature_sends_and_download()
    {
        await CreateSeriesMissingIfAsync("01", "F001");

        var first = await IssueAsync(Invoice());
        var second = await IssueAsync(Invoice());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.GetProperty("seriesNumber").GetString(), Is.EqualTo("F001-00000001"));
            Assert.That(second.GetProperty("seriesNumber").GetString(), Is.EqualTo("F001-00000002"), "Sin saltos ni duplicados.");
            Assert.That(first.GetProperty("status").GetString(), Is.EqualTo("Accepted"));
            Assert.That(first.GetProperty("total").GetDecimal(), Is.EqualTo(118.00m));
            Assert.That(first.GetProperty("totalIgv").GetDecimal(), Is.EqualTo(18.00m));
            Assert.That(first.GetProperty("amountInWords").GetString(), Is.EqualTo("CIENTO DIECIOCHO CON 00/100 SOLES"));
            Assert.That(first.GetProperty("hash").GetString(), Is.Not.Empty);
            Assert.That(first.GetProperty("sunatMessage").GetString(), Does.StartWith("SUNAT aceptó el comprobante."));
            Assert.That(first.GetProperty("hasCdr").GetBoolean(), Is.True);
            Assert.That(first.TryGetProperty("id", out _), Is.False, "La API no muestra el Id interno.");
        }

        var id = first.GetProperty("publicId").GetGuid();
        var xml = await _client.GetAsync($"/api/documents/{id}/xml");
        var cdr = await _client.GetAsync($"/api/documents/{id}/cdr");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(xml.Content.Headers.ContentDisposition?.FileName, Is.EqualTo("20131312955-01-F001-1.xml"));
            Assert.That(XmlSigner.IsValidSignature(await xml.Content.ReadAsByteArrayAsync(), _sunat.LastCertificate), Is.True);
            Assert.That(XmlSigner.ReadHash(await xml.Content.ReadAsByteArrayAsync()), Is.EqualTo(first.GetProperty("hash").GetString()));
            Assert.That(cdr.Content.Headers.ContentDisposition?.FileName, Is.EqualTo("R-20131312955-01-F001-1.zip"));
        }

        var detail = await Json(await _client.GetAsync($"/api/documents/{id}"));
        Assert.That(detail.GetProperty("items")[0].GetProperty("description").GetString(), Is.EqualTo("Pollo a la brasa"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_invoice_numbers_signature_sends_and_download), AllowFailure = true)]
    public async Task The_receipt_can_go_without_customer_until_the_amount_of_the_standard()
    {
        await CreateSeriesMissingIfAsync("03", "B001");

        var receipt = await IssueAsync(new
        {
            documentType = "03",
            series = "B001",
            items = new[] { new { description = "Gaseosa", quantity = 2, unitPrice = 5.50 } }
        });
        var large = await IssueAsync(new
        {
            documentType = "03",
            series = "B001",
            items = new[] { new { description = "Banquete", quantity = 1, unitPrice = 800 } }
        }, HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(receipt.GetProperty("customerDocumentType").GetString(), Is.EqualTo("0"));
            Assert.That(receipt.GetProperty("customerName").GetString(), Is.EqualTo(DocumentService.SeveralCustomer));
            Assert.That(receipt.GetProperty("status").GetString(), Is.EqualTo("Accepted"));
            Assert.That(Errors(large).GetProperty("customer.documentType")[0].GetString(), Does.Contain("debe identificar al cliente"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_receipt_can_go_without_customer_until_the_amount_of_the_standard), AllowFailure = true)]
    public async Task The_errors_of_data_not_spend_number()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var before = await NumberNextAsync("01", "F001");

        var withDni = await IssueAsync(new
        {
            documentType = "01",
            series = "F001",
            customer = new
            {
                documentType = "1",
                documentNumber = "45678901",
                name = "Ana Quispe"
            },
            items = new[] { new { description = "", quantity = 0, unitPrice = 10 } }
        }, HttpStatusCode.BadRequest);

        var errors = Errors(withDni);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(errors.TryGetProperty("items[0].description", out _), Is.True);
            Assert.That(errors.TryGetProperty("items[0].quantity", out _), Is.True);
            Assert.That(await NumberNextAsync("01", "F001"), Is.EqualTo(before));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_errors_of_data_not_spend_number), AllowFailure = true)]
    public async Task The_same_password_of_idempotency_returns_the_same_document()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var before = await NumberNextAsync("01", "F001");

        var first = await IssueAsync(Invoice("pedido-123"));
        var repeated = await IssueAsync(Invoice("pedido-123"));
        var different = await _client.PostAsJsonAsync("/api/documents", Invoice("pedido-123", false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(repeated.GetProperty("publicId").GetGuid(), Is.EqualTo(first.GetProperty("publicId").GetGuid()));
            Assert.That(different.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await NumberNextAsync("01", "F001"), Is.EqualTo(before + 1));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_same_password_of_idempotency_returns_the_same_document), AllowFailure = true)]
    public async Task If_sunat_not_responds_remains_for_retry_and_can_resend()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        _sunat.Respond = _ => new SunatResponse(SubmissionResult.TemporaryError, null, "No se pudo comunicar con SUNAT. Lo volveremos a enviar automáticamente.", "timeout", [], null, 60000);

        var pending = await IssueAsync(Invoice());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pending.GetProperty("status").GetString(), Is.EqualTo("SubmissionError"));
            Assert.That(pending.GetProperty("nextAttemptAt").ValueKind, Is.EqualTo(JsonValueKind.String));
            Assert.That(pending.GetProperty("submissionAttempts").GetInt32(), Is.EqualTo(1));
        }

        _sunat.Respond = FakeSunat.Accepted;
        var id = pending.GetProperty("publicId").GetGuid();
        var resent = await Json(await _client.PostAsync($"/api/documents/{id}/resend", null));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resent.GetProperty("status").GetString(), Is.EqualTo("Accepted"));
            Assert.That(resent.GetProperty("submissionAttempts").GetInt32(), Is.EqualTo(2));
            Assert.That(resent.GetProperty("nextAttemptAt").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }

        var otherTime = await _client.PostAsync($"/api/documents/{id}/resend", null);
        Assert.That(otherTime.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "Un comprobante aceptado no se reenvía.");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(If_sunat_not_responds_remains_for_retry_and_can_resend), AllowFailure = true)]
    public async Task A_rejection_of_sunat_remains_registered_with_its_message()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        _sunat.Respond = _ => new SunatResponse(SubmissionResult.Rejected, "3244", "SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244).", null, [], null, 300);

        var rejected = await IssueAsync(Invoice());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rejected.GetProperty("status").GetString(), Is.EqualTo("Rejected"));
            Assert.That(rejected.GetProperty("sunatCode").GetString(), Is.EqualTo("3244"));
            Assert.That(rejected.GetProperty("sunatMessage").GetString(), Is.EqualTo("SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244)."));
        }
        var resend = await _client.PostAsync($"/api/documents/{rejected.GetProperty("publicId").GetGuid()}/resend", null);
        var conflict = await Json(resend);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(conflict.GetProperty("message").GetString(), Does.Contain("Emite uno nuevo"));
            Assert.That(conflict.GetProperty("messageCode").GetString(), Is.EqualTo("DocumentMessages.Message003"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(A_rejection_of_sunat_remains_registered_with_its_message), AllowFailure = true)]
    public async Task The_worker_sends_the_pending_of_all_the_companies()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var pending = await IssueAsync(Invoice(sendNow: false));
        Assert.That(pending.GetProperty("status").GetString(), Is.EqualTo("SubmissionPending"));
        var id = pending.GetProperty("publicId").GetGuid();

        // Lo mismo que hace SunatDispatchJob: un alcance sin filtro de empresa por comprobante.
        List<Guid> bySend;
        using (var scope = _factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().RemoveFilter();
            bySend = await scope.ServiceProvider.GetRequiredService<IDocumentRepository>().ListBySendAsync(DateTime.UtcNow, 20);
        }

        Assert.That(bySend, Does.Contain(id));
        using (var scope = _factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().RemoveFilter();
            var response = await scope.ServiceProvider.GetRequiredService<IDocumentSubmitter>().SendAsync(id);
            Assert.That(response?.Result, Is.EqualTo(SubmissionResult.Accepted));
        }

        var detail = await Json(await _client.GetAsync($"/api/documents/{id}"));
        Assert.That(detail.GetProperty("status").GetString(), Is.EqualTo("Accepted"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_worker_sends_the_pending_of_all_the_companies), AllowFailure = true)]
    public async Task The_list_filters_and_searches_by_series_and_number()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        await IssueAsync(Invoice());

        var all = await Json(await _client.GetAsync("/api/documents"));
        var byNumber = await Json(await _client.GetAsync("/api/documents?search=f001-00000002"));
        var rejectedItems = await Json(await _client.GetAsync("/api/documents?status=Rejected"));
        var receipts = await Json(await _client.GetAsync("/api/documents?documentType=03"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(all.GetProperty("total").GetInt32(), Is.GreaterThanOrEqualTo(5));
            Assert.That(byNumber.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("seriesNumber").GetString()), Is.EqualTo(SearchResult));
            Assert.That(rejectedItems.GetProperty("items").EnumerateArray().All(c => c.GetProperty("status").GetString() == "Rejected"), Is.True);
            Assert.That(receipts.GetProperty("items").EnumerateArray().All(c => c.GetProperty("documentType").GetString() == "03"), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<int> NumberNextAsync(string type, string code)
    {
        var series = await Json(await _client.GetAsync($"/api/series?documentType={type}"));

        return series.EnumerateArray().Single(s => s.GetProperty("code").GetString() == code).GetProperty("numberNext").GetInt32();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_list_filters_and_searches_by_series_and_number), AllowFailure = true)]
    public async Task The_customer_written_to_issue_remains_registered_and_complete_the_next_time()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var before = await _client.GetAsync("/api/customers/query?documentType=6&number=20100066603");
        Assert.That(before.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "No está registrado ni en el padrón simulado.");

        await IssueAsync(new
        {
            documentType = "01",
            series = "F001",
            customer = new
            {
                documentType = "6",
                documentNumber = "20100066603",
                name = "Comercial Nueva S.A.C.",
                address = "Jr. Lampa 456"
            },
            items = new[] { new { description = "Servicio", quantity = 1, unitPrice = 100 } }
        });

        var after = await Json(await _client.GetAsync("/api/customers/query?documentType=6&number=20100066603"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.GetProperty("source").GetString(), Is.EqualTo("Customer"));
            Assert.That(after.GetProperty("name").GetString(), Is.EqualTo("Comercial Nueva S.A.C."));
            Assert.That(after.GetProperty("address").GetString(), Is.EqualTo("Jr. Lampa 456"));
            Assert.That(after.GetProperty("publicId").ValueKind, Is.EqualTo(JsonValueKind.String));
        }

        // Otra venta al mismo RUC no crea un cliente repetido.
        await IssueAsync(new
        {
            documentType = "01",
            series = "F001",
            customer = new
            {
                documentType = "6",
                documentNumber = "20100066603",
                name = "Comercial Nueva S.A.C."
            },
            items = new[] { new { description = "Servicio", quantity = 1, unitPrice = 50 } }
        });
        var customers = await Json(await _client.GetAsync("/api/customers?search=20100066603"));
        Assert.That(customers.GetProperty("total").GetInt32(), Is.EqualTo(1));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_customer_written_to_issue_remains_registered_and_complete_the_next_time), AllowFailure = true)]
    public async Task If_not_is_customer_searches_in_sunat_or_reniec_and_notifies_if_the_ruc_has_problems()
    {
        var ruc = await Json(await _client.GetAsync("/api/customers/query?documentType=6&number=20600012348"));
        var dni = await Json(await _client.GetAsync("/api/customers/query?documentType=1&number=45678912"));
        var bad = await _client.GetAsync("/api/customers/query?documentType=6&number=20600012349");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ruc.GetProperty("source").GetString(), Is.EqualTo("Sunat"));
            Assert.That(ruc.GetProperty("name").GetString(), Is.EqualTo("DISTRIBUIDORA ANDINA S.A.C."));
            Assert.That(ruc.GetProperty("notice").GetString(), Does.Contain("BAJA DE OFICIO"));
            Assert.That(ruc.GetProperty("publicId").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(dni.GetProperty("source").GetString(), Is.EqualTo("Reniec"));
            Assert.That(dni.GetProperty("name").GetString(), Is.EqualTo("ANA QUISPE ROJAS"));
            Assert.That(bad.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(Errors(await Json(bad)).GetProperty("documentNumber")[0].GetString(), Does.Contain("no es válido"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(If_not_is_customer_searches_in_sunat_or_reniec_and_notifies_if_the_ruc_has_problems), AllowFailure = true)]
    public async Task The_date_of_issuance_can_be_of_until_three_days_back_but_not_future()
    {
        await CreateSeriesMissingIfAsync("03", "B001");
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        // <summary>
        // Crea el cuerpo de una boleta de prueba con la fecha indicada.
        // </summary>
        // <param name="date">Fecha de emisión que se enviará en la boleta.</param>
        // <returns>El cuerpo anónimo para la solicitud de emisión.</returns>
        static object Receipt(DateOnly date)
        {
            return new
            {
                documentType = "03",
                series = "B001",
                issueDate = date.ToString("yyyy-MM-dd"),
                items = new[] { new { description = "Gaseosa", quantity = 1, unitPrice = 5 } }
            }
            ;
        }
        var previous = await IssueAsync(Receipt(today.AddDays(-2)));
        var oldVery = await IssueAsync(Receipt(today.AddDays(-4)), HttpStatusCode.BadRequest);
        var future = await IssueAsync(Receipt(today.AddDays(1)), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(previous.GetProperty("issueDate").GetString(), Does.StartWith(today.AddDays(-2).ToString("yyyy-MM-dd")));
            Assert.That(Errors(oldVery).GetProperty("issueDate")[0].GetString(), Does.Contain("3 días"));
            Assert.That(oldVery.GetProperty("messageCodes").GetProperty("issueDate")[0].GetString(), Is.EqualTo("ValidationDetails.EmissionDateLimit"));
            Assert.That(Errors(future).GetProperty("issueDate")[0].GetString(), Does.Contain("posterior a hoy"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(The_date_of_issuance_can_be_of_until_three_days_back_but_not_future), AllowFailure = true)]
    public async Task The_invoice_to_credit_carries_its_installments()
    {
        await CreateSeriesMissingIfAsync("01", "F001");
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        // <summary>
        // Crea el cuerpo de una factura al crédito con las cuotas especificadas.
        // </summary>
        // <param name="installments">Cuotas de pago que se incluirán en la factura.</param>
        // <returns>El cuerpo anónimo para la solicitud de emisión.</returns>
        static object Credit(params (decimal Amount, DateOnly Expires)[] installments)
        {
            return new
            {
                documentType = "01",
                series = "F001",
                customer = new
                {
                    documentType = "6",
                    documentNumber = CustomerRuc,
                    name = "Cliente Uno S.A.C."
                },
                items = new[] { new { description = "Pollo a la brasa", quantity = 2, unitPrice = 59.00 } },
                paymentTerms = "Credit",
                installments = installments.Select(c => new { amount = c.Amount, dueDate = c.Expires.ToString("yyyy-MM-dd") }).ToArray()
            }
            ;
        }
        var invoice = await IssueAsync(Credit((60m, today.AddDays(30)), (58m, today.AddDays(60))));
        var withoutInstallments = await IssueAsync(Credit(), HttpStatusCode.BadRequest);
        var expired = await IssueAsync(Credit((118m, today)), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.GetProperty("paymentTerms").GetString(), Is.EqualTo("Credit"));
            Assert.That(invoice.GetProperty("installments").GetArrayLength(), Is.EqualTo(2));
            Assert.That(Errors(withoutInstallments).GetProperty("installments")[0].GetString(), Does.Contain("al menos una cuota"));
            Assert.That(Errors(expired).GetProperty("installments")[0].GetString(), Does.Contain("posterior a la fecha de emisión"));
        }
    }
}