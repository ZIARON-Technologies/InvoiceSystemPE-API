using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.Seed;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba los controles HTTP del registro de tarjetas de prueba.</summary>
[TestFixture]
public sealed class PaymentCardEndpointsTests
{
    /// <summary>El registro exige sesión, empresa propia y confirmación reciente de contraseña.</summary>
    [Test]
    public async Task Record_requires_reauthentication_and_not_exposes_references()
    {
        var baseName = $"tarjetas-{Guid.NewGuid()}";
        var gateway = new TestGateway();
        await using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(baseName);
                services.RemoveAll<ICardGateway>();
                services.AddSingleton<ICardGateway>(gateway);
                services.RemoveAll<PaymentCardOptions>();
                services.AddSingleton(new PaymentCardOptions { TermsVersion = "prueba-1", TermsUrl = "https://ejemplo.invalid/terms", TermsText = "Condiciones de prueba" });
            });
        });
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Plans.Add(new SubscriptionPlan { Id = 1, Code = "TRIAL", Name = "Prueba", Description = "Prueba", MaxCompanies = 1, MaxUsers = 2, MaxMonthlyDocuments = 50 });
            db.Ubigeos.Add(new Ubigeo { Code = "150122", Department = "LIMA", Province = "LIMA", District = "MIRAFLORES" });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var request = new { idempotencyKey = Guid.NewGuid(), acceptsTerms = true, termsVersion = "prueba-1", conditionFingerprint = new PaymentCardOptions { TermsText = "Condiciones de prueba" }.ConditionFingerprint(), token = "tkn_test_ficticio", contact = new { names = "Ana", surnames = "Prueba", email = "ana@example.invalid", address = "Dirección", city = "Lima", countryCode = "PE", phone = "999999999" } };
        var anonymous = await client.PostAsJsonAsync("/api/settings/plan/cards", request);
        Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var password = "Prueba2027!";
        var record = await client.PostAsJsonAsync("/api/auth/sign-up", new { names = "Ana", paternalSurname = "Prueba", maternalSurname = "Prueba", email = "ana@example.invalid", password });
        Assert.That(record.IsSuccessStatusCode, Is.True);
        var session = await Value(await client.PostAsJsonAsync("/api/auth/sign-in", new { email = "ana@example.invalid", password }));
        Token(client, session);
        var company = await Value(await client.PostAsJsonAsync("/api/companies", new { ruc = "20131312955", legalName = "Empresa Prueba", address = "Dirección", ubigeo = "150122" }));
        session = await Value(await client.PostAsJsonAsync("/api/auth/company", new { publicId = company.GetProperty("publicId").GetGuid() }));
        Token(client, session);

        var terms = await client.GetAsync("/api/settings/plan/cards/terms");
        Assert.That(terms.Headers.CacheControl?.NoStore, Is.True);
        var publishedTerms = await Value(terms);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(publishedTerms.GetProperty("version").GetString(), Is.EqualTo("prueba-1"));
            Assert.That(publishedTerms.GetProperty("text").GetString(), Is.EqualTo("Condiciones de prueba"));
            Assert.That(publishedTerms.GetProperty("fingerprint").GetString(), Is.EqualTo(request.conditionFingerprint));
        }
        var withoutReauthenticate = await client.PostAsJsonAsync("/api/settings/plan/cards", request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutReauthenticate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(gateway.Creations, Is.Zero);
        }
        session = await Value(await client.PostAsJsonAsync("/api/my-profile/security/reauthenticate", new { password }));
        Token(client, session);
        var previousTerms = new { request.idempotencyKey, request.acceptsTerms, request.termsVersion, conditionFingerprint = new string('0', 64), request.token, request.contact };
        var rejected = await client.PostAsJsonAsync("/api/settings/plan/cards", previousTerms);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(gateway.Creations, Is.Zero);
        }
        var response = await client.PostAsJsonAsync("/api/settings/plan/cards", request);
        var content = await response.Content.ReadAsStringAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(content, Does.Not.Contain("cus_test_ficticio").And.Not.Contain("crd_test_ficticia").And.Not.Contain("tkn_test_ficticio"));
            Assert.That(gateway.Creations, Is.EqualTo(1));
        }

        var cardId = (await Value(response)).GetProperty("id").GetGuid();
        var query = await client.GetAsync($"/api/settings/plan/cards/{cardId}/acceptance");
        Assert.That(query.Headers.CacheControl?.NoStore, Is.True);
        var acceptance = await Value(query);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(acceptance.GetProperty("text").GetString(), Is.EqualTo("Condiciones de prueba"));
            Assert.That(acceptance.GetProperty("fingerprint").GetString(), Is.EqualTo(request.conditionFingerprint));
            Assert.That(await query.Content.ReadAsStringAsync(), Does.Not.Contain("cus_test_ficticio").And.Not.Contain("crd_test_ficticia"));
            Assert.That((await client.GetAsync($"/api/settings/plan/cards/{Guid.NewGuid()}/acceptance")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }
    }

    private static async Task<JsonElement> Value(HttpResponseMessage response)
    {
        Assert.That(response.IsSuccessStatusCode, Is.True, await response.Content.ReadAsStringAsync());
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("value", out var value) ? value : json;
    }

    private static void Token(HttpClient client, JsonElement session)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
    }

    private sealed class TestGateway : ICardGateway
    {
        public int Creations { get; private set; }

        public bool Available()
        {
            return true;
        }

        public Task<string> CreateCustomerAsync(GatewayCustomerData data, CancellationToken cancellationToken = default)
        {
            return Task.FromResult("cus_test_ficticio");
        }

        public Task<GatewayCard> CreateCardAsync(string customerId, string temporaryToken, CancellationToken cancellationToken = default)
        {
            Creations++;
            return Task.FromResult(new GatewayCard("crd_test_ficticia", customerId, "Visa", "1234"));
        }

        public Task DeleteCardAsync(string cardId, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<GatewayCard> QueryCardAsync(string cardId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new GatewayCard(cardId, "cus_test_ficticio", "Visa", "1234"));
        }
    }
}