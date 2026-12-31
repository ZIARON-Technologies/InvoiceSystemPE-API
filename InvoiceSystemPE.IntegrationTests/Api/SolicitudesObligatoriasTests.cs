using InvoiceSystemPE.WebAPI.Controllers;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba que los campos de valor obligatorios no se omitan en las solicitudes JSON.</summary>
[TestFixture]
public sealed class SolicitudesObligatoriasTests
{
    /// <summary>La omisión de una decisión no equivale a seleccionar falso.</summary>
    [Test]
    public void Estado_requiere_campo_y_acepta_falso_explicito()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ClientesController.EstadoRequest>("{}", opciones));
        var solicitud = JsonSerializer.Deserialize<ClientesController.EstadoRequest>("""{"activo":false}""", opciones);

        Assert.That(solicitud.Activo, Is.False);
    }

    /// <summary>La selección de empresa debe indicar un identificador de forma explícita.</summary>
    [Test]
    public void Cambio_de_empresa_requiere_identificador()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AuthController.CambiarEmpresaRequest>("{}", opciones));
    }
}