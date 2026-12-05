using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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
    public async Task Health_responde_200_con_estado_OK()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(envelope.GetProperty("status").GetBoolean(), Is.True);
            Assert.That(envelope.GetProperty("value").GetProperty("status").GetString(), Is.EqualTo("OK"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Swagger_documenta_los_endpoints_con_sus_comentarios()
    {
        var documento = await _client.GetStringAsync("/swagger/v1/swagger.json");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(documento, Does.Contain("/api/comprobantes/{idPublico}/reenviar"));
            Assert.That(documento, Does.Contain("/api/series"));
            Assert.That(documento, Does.Contain("Emite una factura, boleta o nota electrónica y la envía a SUNAT"), "Incluye los comentarios /// de los controladores.");
            Assert.That(documento, Does.Contain("Serie activa del tipo de documento"), "Incluye los comentarios /// de los modelos.");
        }
    }
}