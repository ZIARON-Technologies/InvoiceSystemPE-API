using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.IntegrationTests.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Idiomas y textos en la base (decisión 29): carga inicial sin pisar lo editado, consulta de textos por idioma y
/// mensajes de la API traducidos según <c>Accept-Language</c>.
/// </summary>
[TestFixture]
public class LocalizationTests
{
    /// <summary>
    /// Fábrica de la API con una base en memoria ya cargada con los textos.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory;

    /// <summary>
    /// Cliente HTTP de la API.
    /// </summary>
    private HttpClient _client;

    /// <summary>
    /// Nombre de la base en memoria de esta prueba.
    /// </summary>
    private readonly string _database = $"localization-{Guid.NewGuid()}";

    /// <summary>
    /// Crea la API con la base en memoria y carga los idiomas y textos.
    /// </summary>
    /// <returns>Una tarea que termina al cargar los textos.</returns>
    [OneTimeSetUp]
    public async Task SetUp()
    {
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddSeededInMemoryDatabase(_database);
        }));
        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        await SeedLoader.LoadPlansAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>
    /// Libera la API y su cliente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>
    /// Un idioma sin región o de otra región toma el idioma activo de la base con el mismo idioma.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Language_without_region_matches_the_active_language()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/texts/fr-FR");
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-GB"));

        var response = await _client.SendAsync(request);
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        var texts = await _client.GetFromJsonAsync<JsonElement>("/api/texts/en?area=api");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(envelope.GetProperty("message").GetString(), Is.EqualTo("That language is not available."));
            Assert.That(texts.GetProperty("value").GetProperty("language").GetString(), Is.EqualTo("en-US"));
        }
    }

    /// <summary>
    /// Los idiomas disponibles traen primero el de por defecto.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Languages_list_the_default_first()
    {
        var envelope = await _client.GetFromJsonAsync<JsonElement>("/api/languages");
        var codes = envelope.GetProperty("value").EnumerateArray().Select(l => l.GetProperty("code").GetString()).ToList();

        Assert.That(codes, Is.EqualTo(new List<string> { "es-PE", "en-US" }));
    }

    /// <summary>
    /// Los textos de un idioma llegan con su versión como ETag y, si no cambiaron, responde 304.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Texts_come_with_their_version_and_support_not_modified()
    {
        var response = await _client.GetAsync("/api/texts/en-US?area=api");
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        var etag = response.Headers.ETag;

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/texts/en-US?area=api");
        request.Headers.IfNoneMatch.Add(etag);
        var repeated = await _client.SendAsync(request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(envelope.GetProperty("value").GetProperty("texts").GetProperty("Customer.NotFound").GetString(), Is.Not.Empty);
            Assert.That(etag, Is.Not.Null);
            Assert.That(repeated.StatusCode, Is.EqualTo(HttpStatusCode.NotModified));
        }
    }

    /// <summary>
    /// Un idioma que no existe responde 404 con el mensaje en el idioma que pide el navegador.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Api_messages_follow_accept_language()
    {
        using var english = new HttpRequestMessage(HttpMethod.Get, "/api/texts/fr-FR");
        english.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));
        using var spanish = new HttpRequestMessage(HttpMethod.Get, "/api/texts/fr-FR");

        var englishResponse = await _client.SendAsync(english);
        var spanishResponse = await _client.SendAsync(spanish);
        var englishEnvelope = await englishResponse.Content.ReadFromJsonAsync<JsonElement>();
        var spanishEnvelope = await spanishResponse.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(englishResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(englishEnvelope.GetProperty("message").GetString(), Is.EqualTo("That language is not available."));
            Assert.That(spanishEnvelope.GetProperty("message").GetString(), Is.EqualTo("Ese idioma no está disponible."));
        }
    }

    /// <summary>
    /// Un área que no existe se rechaza con su campo y su mensaje traducido.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Field_messages_are_translated_too()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/texts/en-US?area=pdf");
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));

        var response = await _client.SendAsync(request);
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(envelope.GetProperty("message").GetString(), Is.EqualTo("Check the highlighted data."));
            Assert.That(envelope.GetProperty("metadata").GetProperty("area")[0].GetString(), Is.EqualTo("Choose a valid text area: api, email or ui."));
        }
    }

    /// <summary>
    /// Sin <c>Accept-Language</c>, la API responde en el idioma guardado en el perfil del usuario.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Without_accept_language_the_profile_language_is_used()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var email = $"idioma-{Guid.NewGuid():N}@ejemplo.pe";
        const string password = "Factura2027";
        await client.PostAsJsonAsync("/api/auth/sign-up", new { names = "Ana", paternalSurname = "Torres", maternalSurname = "Prado", email, password });
        var first = await SignInAsync(client, email, password);
        using (var update = new HttpRequestMessage(HttpMethod.Put, "/api/my-profile") { Content = JsonContent.Create(new { names = "Ana", paternalSurname = "Torres", maternalSurname = "Prado", language = "en-US" }) })
        {
            update.Headers.Authorization = new AuthenticationHeaderValue("Bearer", first);
            (await client.SendAsync(update)).EnsureSuccessStatusCode();
        }

        var token = await SignInAsync(client, email, password);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/texts/fr-FR");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var envelope = await (await client.SendAsync(request)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.That(envelope.GetProperty("message").GetString(), Is.EqualTo("That language is not available."));
    }

    /// <summary>
    /// El catálogo de planes sale con el nombre, la descripción y los beneficios en el idioma pedido.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Plans_follow_the_requested_language()
    {
        using var english = new HttpRequestMessage(HttpMethod.Get, "/api/settings/plan/catalog");
        english.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));
        var englishPlans = (await (await _client.SendAsync(english)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value");
        var spanishPlans = (await _client.GetFromJsonAsync<JsonElement>("/api/settings/plan/catalog")).GetProperty("value");
        var englishTrial = englishPlans.EnumerateArray().Single(p => p.GetProperty("code").GetString() == "TRIAL");
        var spanishTrial = spanishPlans.EnumerateArray().Single(p => p.GetProperty("code").GetString() == "TRIAL");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(englishTrial.GetProperty("name").GetString(), Is.EqualTo("Trial period"));
            Assert.That(englishTrial.GetProperty("benefits")[0].GetString(), Is.EqualTo("30 days to explore the system"));
            Assert.That(spanishTrial.GetProperty("name").GetString(), Is.EqualTo("Período de prueba"));
        }
    }

    /// <summary>
    /// Inicia sesión y devuelve el token de acceso.
    /// </summary>
    /// <param name="client">Cliente HTTP.</param>
    /// <param name="email">Correo del usuario.</param>
    /// <param name="password">Contraseña.</param>
    /// <returns>El token de acceso.</returns>
    private static async Task<string> SignInAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password });
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();

        return envelope.GetProperty("value").GetProperty("accessToken").GetString();
    }
}