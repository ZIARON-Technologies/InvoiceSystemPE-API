using InvoiceSystemPE.WebAPI.Controllers;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba que los campos de valor obligatorios no se omitan en las solicitudes JSON.</summary>
[TestFixture]
public sealed class RequiredRequestTests
{
    /// <summary>La omisión de una decisión no equivale a seleccionar falso.</summary>
    [Test]
    public void Status_requires_field_and_accepts_fake_explicit()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CustomerController.StatusRequest>("{}", options));
        var request = JsonSerializer.Deserialize<CustomerController.StatusRequest>("""{"active":false}""", options);

        Assert.That(request.Active, Is.False);
    }

    /// <summary>La selección de empresa debe indicar un identificador de forma explícita.</summary>
    [Test]
    public void Change_of_company_requires_identifier()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AuthController.ChangeCompanyRequest>("{}", options));
    }
}