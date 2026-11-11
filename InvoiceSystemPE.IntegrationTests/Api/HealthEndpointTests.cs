using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Levanta la API en memoria y verifica que responde.</summary>
[TestFixture]
public class HealthEndpointTests
{
    private WebApplicationFactory<WebAPI.Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<WebAPI.Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Health_responde_200_con_estado_OK()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.That(body?.Status, Is.EqualTo("OK"));
    }

    private sealed record HealthResponse(string Status, string Service, string Version, string Environment);
}
