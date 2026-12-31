using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.Seed;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Levanta la API en memoria y verifica que responde.
/// </summary>
[TestFixture]
public class HealthEndpointTests
{

    /// <summary>
    /// Almacena el estado asociado a _factory.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory;

    /// <summary>
    /// Almacena el estado asociado a _client.
    /// </summary>
    private HttpClient _client;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<WebAPI.Program>();
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Health_responds_200_with_status_ok()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(envelope.GetProperty("status").GetBoolean(), Is.True);
            Assert.That(envelope.GetProperty("value").GetProperty("status").GetString(), Is.EqualTo("OK"));
            Assert.That(envelope.GetProperty("value").GetProperty("version").GetString(), Is.Not.Empty, "Versión calculada por MinVer.");
            Assert.That(envelope.GetProperty("value").GetProperty("version").GetString(), Does.Not.Contain("+"), "Sin los metadatos del commit.");
        }
    }

    /// <summary>Con la base de datos disponible, la preparación responde 200 con el detalle de cada dependencia.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Ready_responds_200_when_the_base_responds()
    {
        var dataBase = $"health-{Guid.NewGuid()}";
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddSeededInMemoryDatabase(dataBase);
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var value = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value");
        var dependency = value.GetProperty("dependencies")[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.GetProperty("status").GetString(), Is.EqualTo("OK"));
            Assert.That(dependency.GetProperty("name").GetString(), Is.EqualTo("dataBase"));
            Assert.That(dependency.GetProperty("available").GetBoolean(), Is.True);
            Assert.That(value.GetProperty("dependencies")[1].GetProperty("name").GetString(), Is.EqualTo("storage"));
            Assert.That(value.GetProperty("dependencies")[1].GetProperty("available").GetBoolean(), Is.True);
        }
    }

    /// <summary>Si una dependencia no responde, la preparación responde 503 para que el despliegue no envíe tráfico.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Ready_responds_503_when_one_dependency_not_responds()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDependencyChecker>();
            services.AddScoped<IDependencyChecker, NoDatabaseChecker>();
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(envelope.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(envelope.GetProperty("messageCode").GetString(), Is.EqualTo("Availability.ServiceNotReady"));
            Assert.That(envelope.GetProperty("metadata").GetProperty("status").GetString(), Is.EqualTo("UNAVAILABLE"));
            Assert.That(envelope.GetProperty("metadata").GetProperty("dependencies")[0].GetProperty("available").GetBoolean(), Is.False);
        }
    }

    /// <summary>El estado de los servicios externos responde sin sesión y siempre con 200, aunque alguno falle.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task External_responds_200_without_session_with_the_status_of_each_service()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IExternalServiceChecker>();
            services.AddScoped<IExternalServiceChecker, FakeExternalServiceChecker>();
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/external");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var services = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value").GetProperty("services");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(services[0].GetProperty("name").GetString(), Is.EqualTo("sunatBeta"));
            Assert.That(services[1].GetProperty("status").GetString(), Is.EqualTo(CheckedExternalService.NotAvailable));
        }
    }

    /// <summary>Verificador de prueba de servicios externos: no sale a internet.</summary>
    private sealed class FakeExternalServiceChecker : IExternalServiceChecker
    {
        /// <summary>Devuelve SUNAT beta disponible y Culqi caído.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El estado simulado.</returns>
        public Task<ExternalServicesCheck> VerifyAsync(CancellationToken cancellationToken = default)
        {
            var services = new List<CheckedExternalService>
            {
                new("sunatBeta", true, CheckedExternalService.Available, 120),
                new("culqi", false, CheckedExternalService.NotAvailable, 5000)
            };
            return Task.FromResult(new ExternalServicesCheck(DateTime.UtcNow, services));
        }
    }

    /// <summary>Verificador de prueba: la base de datos no responde.</summary>
    private sealed class NoDatabaseChecker : IDependencyChecker
    {
        /// <summary>Devuelve la base de datos como no disponible.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El estado de la base de datos.</returns>
        public Task<IReadOnlyList<CheckedDependency>> VerifyAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<CheckedDependency>>([new("dataBase", false)]);
        }
    }

    /// <summary>Swagger no documenta el token de refresco reservado a la cookie.</summary>
    [Test]
    public async Task Swagger_not_exposes_the_token_of_refresh()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var properties = document.GetProperty("components").GetProperty("schemas").GetProperty("SessionData").GetProperty("properties");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(properties.TryGetProperty("accessToken", out _), Is.True);
            Assert.That(properties.TryGetProperty("refreshToken", out _), Is.False);
            Assert.That(properties.TryGetProperty("refreshTokenExpires", out _), Is.False);
        }
    }

    /// <summary>Swagger refleja las envolturas del registro y del inicio de sesión.</summary>
    [Test]
    public async Task Swagger_internal_documents_responses_of_authentication()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var paths = document.GetProperty("paths");
        var record = paths.GetProperty("/api/auth/sign-up").GetProperty("post").GetProperty("responses");
        var income = paths.GetProperty("/api/auth/sign-in").GetProperty("post").GetProperty("responses");
        var download = paths.GetProperty("/api/despatch-advices/{publicId}/cdr").GetProperty("get").GetProperty("responses");
        var report = paths.GetProperty("/api/panel/sales/export-sire").GetProperty("get").GetProperty("responses");
        var shared = paths.GetProperty("/api/public/documents/{token}").GetProperty("get").GetProperty("responses");
        var customers = paths.GetProperty("/api/customers").GetProperty("get").GetProperty("responses");
        var products = paths.GetProperty("/api/products").GetProperty("post").GetProperty("responses");
        var series = paths.GetProperty("/api/series").GetProperty("get").GetProperty("responses");
        var documents = paths.GetProperty("/api/documents").GetProperty("post").GetProperty("responses");
        var despatchAdvices = paths.GetProperty("/api/despatch-advices").GetProperty("get").GetProperty("responses");
        var webhooks = paths.GetProperty("/api/webhooks").GetProperty("post").GetProperty("responses");
        var panel = paths.GetProperty("/api/panel").GetProperty("get").GetProperty("responses");
        var cards = paths.GetProperty("/api/settings/plan/cards").GetProperty("get").GetProperty("responses");
        var quote = paths.GetProperty("/api/settings/plan/quote").GetProperty("post").GetProperty("responses");
        var checkout = paths.GetProperty("/api/settings/plan/orders/{publicId}/checkout").GetProperty("post").GetProperty("responses");
        var custom = paths.GetProperty("/api/settings/plan/custom").GetProperty("post").GetProperty("responses");
        var renewal = paths.GetProperty("/api/settings/plan/renewal/projection").GetProperty("get").GetProperty("responses");
        var coupons = paths.GetProperty("/api/platform/coupons").GetProperty("get").GetProperty("responses");
        var vouchers = paths.GetProperty("/api/platform/vouchers").GetProperty("get").GetProperty("responses");
        var accounts = paths.GetProperty("/api/platform/panel/accounts").GetProperty("get").GetProperty("responses");
        var audit = paths.GetProperty("/api/platform/audit").GetProperty("get").GetProperty("responses");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.GetProperty("201").ToString(), Does.Contain("ApiResponse"));
            Assert.That(record.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(income.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(income.GetProperty("202").ToString(), Does.Contain("ApiResponse"));
            Assert.That(download.TryGetProperty("200", out _), Is.True);
            Assert.That(download.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(download.GetProperty("409").ToString(), Does.Contain("ApiResponse"));
            Assert.That(report.TryGetProperty("200", out _), Is.True);
            Assert.That(report.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(report.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(shared.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(shared.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(customers.GetProperty("200").ToString(), Does.Contain("CustomerDetail"));
            Assert.That(products.GetProperty("201").ToString(), Does.Contain("ProductDetail"));
            Assert.That(series.GetProperty("200").ToString(), Does.Contain("DocumentSeriesDetail"));
            Assert.That(documents.GetProperty("201").ToString(), Does.Contain("DocumentDetail"));
            Assert.That(despatchAdvices.GetProperty("200").ToString(), Does.Contain("DespatchAdviceSummary"));
            Assert.That(webhooks.GetProperty("201").ToString(), Does.Contain("DetailWebhook"));
            Assert.That(panel.GetProperty("200").ToString(), Does.Contain("CompanyPanel"));
            Assert.That(cards.GetProperty("200").ToString(), Does.Contain("PaymentCardDetail"));
            Assert.That(quote.GetProperty("200").ToString(), Does.Contain("PlanQuote"));
            Assert.That(checkout.GetProperty("200").ToString(), Does.Contain("DetailCheckout"));
            Assert.That(custom.GetProperty("200").ToString(), Does.Contain("CustomPlanRequestDetail"));
            Assert.That(renewal.GetProperty("200").ToString(), Does.Contain("RenewalProjection"));
            Assert.That(coupons.GetProperty("200").ToString(), Does.Contain("PromoCouponDetail"));
            Assert.That(vouchers.GetProperty("200").ToString(), Does.Contain("VoucherReview"));
            Assert.That(accounts.GetProperty("200").ToString(), Does.Contain("PlatformAccountDetail"));
            Assert.That(audit.GetProperty("200").ToString(), Does.Contain("AuditLogEntry"));
        }
    }
    /// <summary>La documentación pública describe las respuestas JSON con su envoltura.</summary>
    [Test]
    public async Task Swagger_public_documents_responses_typed()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/swagger/public-v1/swagger.json");
        var paths = document.GetProperty("paths");
        var creation = paths.GetProperty("/api/v1/documents").GetProperty("post").GetProperty("responses");
        var despatchAdvice = paths.GetProperty("/api/v1/despatch-advices/{publicId}").GetProperty("get").GetProperty("responses");
        var download = paths.GetProperty("/api/v1/documents/{publicId}/xml").GetProperty("get").GetProperty("responses");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creation.GetProperty("201").ToString(), Does.Contain("ApiResponse"));
            Assert.That(creation.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(despatchAdvice.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(despatchAdvice.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(download.TryGetProperty("200", out _), Is.True);
            Assert.That(download.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(download.GetProperty("409").ToString(), Does.Contain("ApiResponse"));

        }
    }
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Swagger_documents_the_endpoints_with_its_comments()
    {
        var document = await _client.GetStringAsync("/swagger/v1/swagger.json");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(document, Does.Contain("/api/documents/{publicId}/resend"));
            Assert.That(document, Does.Contain("/api/series"));
            Assert.That(document, Does.Contain("Emite una factura, boleta o nota electrónica y la envía a SUNAT"), "Incluye los comentarios /// de los controladores.");
            Assert.That(document, Does.Contain("Serie activa del tipo de documento"), "Incluye los comentarios /// de los modelos.");
        }
    }
}