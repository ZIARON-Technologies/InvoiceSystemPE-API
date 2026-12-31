using InvoiceSystemPE.Infrastructure.Observability;
using System.Diagnostics;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Configuración y protección de datos de la exportación OpenTelemetry.</summary>
[TestFixture]
public sealed class OpenTelemetryTests
{
    /// <summary>
    /// El procesador deja solo el servidor y la plantilla de la ruta, sin valores.
    /// </summary>
    [Test]
    public void The_processor_leaves_only_the_server_and_the_template_of_the_path()
    {
        using var server = new Activity("input");
        server.SetTag("http.route", "api/shared/{token}");
        server.SetTag("url.path", "/api/shared/secret-token");
        server.SetTag("url.query", "token=secreto");
        using var customer = new Activity("output");
        customer.SetTag("url.full", "https://usuario:clave@proveedor.test:8443/v2/charges/chr_live_123?password=secreto#x");
        using var withoutPath = new Activity("404");
        withoutPath.SetTag("url.path", "/not-exists/secret-token");
        using var invalid = new Activity("invalid");
        invalid.SetTag("url.full", "no es una url");

        var processor = new SensitiveDataProcessor(false);
        processor.OnEnd(server);
        processor.OnEnd(customer);
        processor.OnEnd(withoutPath);
        processor.OnEnd(invalid);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(server.GetTagItem("url.path"), Is.EqualTo("api/shared/{token}"));
            Assert.That(server.GetTagItem("url.query"), Is.Null);
            Assert.That(customer.GetTagItem("url.full"), Is.EqualTo("https://proveedor.test:8443"));
            Assert.That(withoutPath.GetTagItem("url.path"), Is.Null);
            Assert.That(invalid.GetTagItem("url.full"), Is.Null);
        }
    }

    /// <summary>
    /// El procesador quita datos personales, SQL, cabeceras, errores y tokens.
    /// </summary>
    [Test]
    public void The_processor_removes_data_personal_sql_headers_errors_and_tokens()
    {
        using var activity = new Activity("prueba");
        activity.SetTag("db.query.text", "SELECT * FROM Usuario WHERE Correo = @p0");
        activity.SetTag("db.statement", "SELECT 1");
        activity.SetTag("db.query.parameter.p0", "ana@example.com");
        activity.SetTag("http.request.header.authorization", "Bearer x");
        activity.SetTag("http.response.header.set-cookie", "isp_session=x");
        activity.SetTag("client.address", "10.0.0.1");
        activity.SetTag("user_agent.original", "Mozilla/5.0");
        activity.SetTag("exception.message", "Valor ana@example.com no válido");
        activity.SetTag("own.value", "Bearer abc.def");
        activity.SetTag("other.value", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.signature");
        activity.SetTag("db.system", "mssql");
        activity.SetStatus(ActivityStatusCode.Error, "Violation of UNIQUE KEY: duplicate key value is (ana@example.com)");

        new SensitiveDataProcessor(false).OnEnd(activity);

        using (Assert.EnterMultipleScope())
        {
            foreach (var label in new[] { "db.query.text", "db.statement", "db.query.parameter.p0", "http.request.header.authorization", "http.response.header.set-cookie", "client.address", "user_agent.original", "exception.message" })
            {
                Assert.That(activity.GetTagItem(label), Is.Null, label);
            }

            Assert.That(activity.GetTagItem("own.value"), Is.EqualTo("[oculto]"));
            Assert.That(activity.GetTagItem("other.value"), Is.EqualTo("[oculto]"));
            Assert.That(activity.GetTagItem("db.system"), Is.EqualTo("mssql"));
            Assert.That(activity.Status, Is.EqualTo(ActivityStatusCode.Error));
            Assert.That(activity.StatusDescription, Is.Null);
        }
    }

    /// <summary>
    /// El texto SQL solo se conserva si se habilita, y nunca sus parámetros.
    /// </summary>
    [Test]
    public void The_text_sql_only_keeps_if_enables_and_never_its_parameters()
    {
        using var activity = new Activity("sql");
        activity.SetTag("db.query.text", "SELECT [Id] FROM [Billing].[Document] WHERE [CompanyId] = @p0");
        activity.SetTag("db.query.parameter.p0", "10");

        new SensitiveDataProcessor(true).OnEnd(activity);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(activity.GetTagItem("db.query.text"), Is.Not.Null);
            Assert.That(activity.GetTagItem("db.query.parameter.p0"), Is.Null);
        }
    }

    /// <summary>
    /// La configuración habilitada exige destino, protocolo y muestreo válidos.
    /// </summary>
    [Test]
    public void The_settings_enabled_requires_destination_protocol_and_sampling_valid()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.DoesNotThrow(() => new OpenTelemetryOptions().Validate());
            Assert.DoesNotThrow(() => new OpenTelemetryOptions { Enabled = true, Endpoint = "http://localhost:4317" }.Validate());
            Assert.Throws<InvalidOperationException>(() => new OpenTelemetryOptions { Enabled = true, Endpoint = "https://usuario:clave@otlp.test" }.Validate());
            Assert.Throws<InvalidOperationException>(() => new OpenTelemetryOptions { Enabled = true, Endpoint = "http://localhost:4317", Protocol = "udp" }.Validate());
            Assert.Throws<InvalidOperationException>(() => new OpenTelemetryOptions { Enabled = true, Endpoint = "http://localhost:4317", SamplingFraction = 2 }.Validate());
        }
    }
}