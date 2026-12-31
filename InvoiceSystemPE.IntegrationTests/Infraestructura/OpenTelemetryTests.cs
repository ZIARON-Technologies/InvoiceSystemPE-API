using InvoiceSystemPE.Infrastructure.Observabilidad;
using System.Diagnostics;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Configuración y protección de datos de la exportación OpenTelemetry.</summary>
[TestFixture]
public sealed class OpenTelemetryTests
{
    [Test]
    public void El_procesador_deja_solo_el_servidor_y_la_plantilla_de_la_ruta()
    {
        using var servidor = new Activity("entrada");
        servidor.SetTag("http.route", "api/compartidos/{token}");
        servidor.SetTag("url.path", "/api/compartidos/token-secreto");
        servidor.SetTag("url.query", "token=secreto");
        using var cliente = new Activity("salida");
        cliente.SetTag("url.full", "https://usuario:clave@proveedor.test:8443/v2/charges/chr_live_123?clave=secreto#x");
        using var sinRuta = new Activity("404");
        sinRuta.SetTag("url.path", "/no-existe/token-secreto");
        using var invalida = new Activity("invalida");
        invalida.SetTag("url.full", "no es una url");

        var procesador = new ProcesadorDatosSensibles(false);
        procesador.OnEnd(servidor);
        procesador.OnEnd(cliente);
        procesador.OnEnd(sinRuta);
        procesador.OnEnd(invalida);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(servidor.GetTagItem("url.path"), Is.EqualTo("api/compartidos/{token}"));
            Assert.That(servidor.GetTagItem("url.query"), Is.Null);
            Assert.That(cliente.GetTagItem("url.full"), Is.EqualTo("https://proveedor.test:8443"));
            Assert.That(sinRuta.GetTagItem("url.path"), Is.Null);
            Assert.That(invalida.GetTagItem("url.full"), Is.Null);
        }
    }

    [Test]
    public void El_procesador_quita_datos_personales_sql_cabeceras_errores_y_tokens()
    {
        using var actividad = new Activity("prueba");
        actividad.SetTag("db.query.text", "SELECT * FROM Usuario WHERE Correo = @p0");
        actividad.SetTag("db.statement", "SELECT 1");
        actividad.SetTag("db.query.parameter.p0", "ana@example.com");
        actividad.SetTag("http.request.header.authorization", "Bearer x");
        actividad.SetTag("http.response.header.set-cookie", "isp_sesion=x");
        actividad.SetTag("client.address", "10.0.0.1");
        actividad.SetTag("user_agent.original", "Mozilla/5.0");
        actividad.SetTag("exception.message", "Valor ana@example.com no válido");
        actividad.SetTag("propio.valor", "Bearer abc.def");
        actividad.SetTag("otro.valor", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.firma");
        actividad.SetTag("db.system", "mssql");
        actividad.SetStatus(ActivityStatusCode.Error, "Violation of UNIQUE KEY: duplicate key value is (ana@example.com)");

        new ProcesadorDatosSensibles(false).OnEnd(actividad);

        using (Assert.EnterMultipleScope())
        {
            foreach (var etiqueta in new[] { "db.query.text", "db.statement", "db.query.parameter.p0", "http.request.header.authorization", "http.response.header.set-cookie", "client.address", "user_agent.original", "exception.message" })
            {
                Assert.That(actividad.GetTagItem(etiqueta), Is.Null, etiqueta);
            }

            Assert.That(actividad.GetTagItem("propio.valor"), Is.EqualTo("[oculto]"));
            Assert.That(actividad.GetTagItem("otro.valor"), Is.EqualTo("[oculto]"));
            Assert.That(actividad.GetTagItem("db.system"), Is.EqualTo("mssql"));
            Assert.That(actividad.Status, Is.EqualTo(ActivityStatusCode.Error));
            Assert.That(actividad.StatusDescription, Is.Null);
        }
    }

    [Test]
    public void El_texto_sql_solo_se_conserva_si_se_habilita_y_nunca_sus_parametros()
    {
        using var actividad = new Activity("sql");
        actividad.SetTag("db.query.text", "SELECT [Id] FROM [Comprobante] WHERE [EmpresaId] = @p0");
        actividad.SetTag("db.query.parameter.p0", "10");

        new ProcesadorDatosSensibles(true).OnEnd(actividad);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actividad.GetTagItem("db.query.text"), Is.Not.Null);
            Assert.That(actividad.GetTagItem("db.query.parameter.p0"), Is.Null);
        }
    }

    [Test]
    public void La_configuracion_habilitada_exige_destino_protocolo_y_muestreo_validos()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.DoesNotThrow(() => new OpcionesOpenTelemetry().Validar());
            Assert.DoesNotThrow(() => new OpcionesOpenTelemetry { Habilitado = true, Endpoint = "http://localhost:4317" }.Validar());
            Assert.Throws<InvalidOperationException>(() => new OpcionesOpenTelemetry { Habilitado = true, Endpoint = "https://usuario:clave@otlp.test" }.Validar());
            Assert.Throws<InvalidOperationException>(() => new OpcionesOpenTelemetry { Habilitado = true, Endpoint = "http://localhost:4317", Protocolo = "udp" }.Validar());
            Assert.Throws<InvalidOperationException>(() => new OpcionesOpenTelemetry { Habilitado = true, Endpoint = "http://localhost:4317", FraccionMuestreo = 2 }.Validar());
        }
    }
}