using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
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
            Assert.That(envelope.GetProperty("value").GetProperty("version").GetString(), Is.Not.Empty, "Versión calculada por MinVer.");
            Assert.That(envelope.GetProperty("value").GetProperty("version").GetString(), Does.Not.Contain("+"), "Sin los metadatos del commit.");
        }
    }

    /// <summary>Con la base de datos disponible, la preparación responde 200 con el detalle de cada dependencia.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Ready_responde_200_cuando_la_base_responde()
    {
        var baseDatos = $"health-{Guid.NewGuid()}";
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var valor = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value");
        var dependencia = valor.GetProperty("dependencias")[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(valor.GetProperty("status").GetString(), Is.EqualTo("OK"));
            Assert.That(dependencia.GetProperty("nombre").GetString(), Is.EqualTo("baseDatos"));
            Assert.That(dependencia.GetProperty("disponible").GetBoolean(), Is.True);
            Assert.That(valor.GetProperty("dependencias")[1].GetProperty("nombre").GetString(), Is.EqualTo("almacenamiento"));
            Assert.That(valor.GetProperty("dependencias")[1].GetProperty("disponible").GetBoolean(), Is.True);
        }
    }

    /// <summary>Si una dependencia no responde, la preparación responde 503 para que el despliegue no envíe tráfico.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Ready_responde_503_cuando_una_dependencia_no_responde()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IVerificadorDependencias>();
            services.AddScoped<IVerificadorDependencias, VerificadorSinBase>();
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(envelope.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(envelope.GetProperty("messageCode").GetString(), Is.EqualTo("Availability.ServiceNotReady"));
            Assert.That(envelope.GetProperty("metadata").GetProperty("status").GetString(), Is.EqualTo("NO_DISPONIBLE"));
            Assert.That(envelope.GetProperty("metadata").GetProperty("dependencias")[0].GetProperty("disponible").GetBoolean(), Is.False);
        }
    }

    /// <summary>El estado de los servicios externos responde sin sesión y siempre con 200, aunque alguno falle.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task External_responde_200_sin_sesion_con_el_estado_de_cada_servicio()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IVerificadorServiciosExternos>();
            services.AddScoped<IVerificadorServiciosExternos, VerificadorExternosFalso>();
        }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/external");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var servicios = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value").GetProperty("servicios");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(servicios[0].GetProperty("nombre").GetString(), Is.EqualTo("sunatBeta"));
            Assert.That(servicios[1].GetProperty("estado").GetString(), Is.EqualTo(ServicioExternoVerificado.NoDisponible));
        }
    }

    /// <summary>Verificador de prueba de servicios externos: no sale a internet.</summary>
    private sealed class VerificadorExternosFalso : IVerificadorServiciosExternos
    {
        /// <summary>Devuelve SUNAT beta disponible y Culqi caído.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El estado simulado.</returns>
        public Task<ServiciosExternosVerificados> VerificarAsync(CancellationToken cancellationToken = default)
        {
            var servicios = new List<ServicioExternoVerificado>
            {
                new("sunatBeta", true, ServicioExternoVerificado.Disponible, 120),
                new("culqi", false, ServicioExternoVerificado.NoDisponible, 5000)
            };
            return Task.FromResult(new ServiciosExternosVerificados(DateTime.UtcNow, servicios));
        }
    }

    /// <summary>Verificador de prueba: la base de datos no responde.</summary>
    private sealed class VerificadorSinBase : IVerificadorDependencias
    {
        /// <summary>Devuelve la base de datos como no disponible.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El estado de la base de datos.</returns>
        public Task<IReadOnlyList<DependenciaVerificada>> VerificarAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<DependenciaVerificada>>([new("baseDatos", false)]);
        }
    }

    /// <summary>Swagger no documenta el token de refresco reservado a la cookie.</summary>
    [Test]
    public async Task Swagger_no_expone_el_token_de_refresco()
    {
        var documento = await _client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var propiedades = documento.GetProperty("components").GetProperty("schemas").GetProperty("SesionDatos").GetProperty("properties");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(propiedades.TryGetProperty("accessToken", out _), Is.True);
            Assert.That(propiedades.TryGetProperty("refreshToken", out _), Is.False);
            Assert.That(propiedades.TryGetProperty("refreshTokenExpires", out _), Is.False);
        }
    }

    /// <summary>Swagger refleja las envolturas del registro y del inicio de sesión.</summary>
    [Test]
    public async Task Swagger_interno_documenta_respuestas_de_autenticacion()
    {
        var documento = await _client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var rutas = documento.GetProperty("paths");
        var registro = rutas.GetProperty("/api/auth/registro").GetProperty("post").GetProperty("responses");
        var ingreso = rutas.GetProperty("/api/auth/iniciar-sesion").GetProperty("post").GetProperty("responses");
        var descarga = rutas.GetProperty("/api/guias-remision/{idPublico}/cdr").GetProperty("get").GetProperty("responses");
        var reporte = rutas.GetProperty("/api/panel/ventas/exportar-sire").GetProperty("get").GetProperty("responses");
        var compartido = rutas.GetProperty("/api/publico/comprobantes/{token}").GetProperty("get").GetProperty("responses");
        var clientes = rutas.GetProperty("/api/clientes").GetProperty("get").GetProperty("responses");
        var productos = rutas.GetProperty("/api/productos").GetProperty("post").GetProperty("responses");
        var series = rutas.GetProperty("/api/series").GetProperty("get").GetProperty("responses");
        var comprobantes = rutas.GetProperty("/api/comprobantes").GetProperty("post").GetProperty("responses");
        var guias = rutas.GetProperty("/api/guias-remision").GetProperty("get").GetProperty("responses");
        var webhooks = rutas.GetProperty("/api/webhooks").GetProperty("post").GetProperty("responses");
        var panel = rutas.GetProperty("/api/panel").GetProperty("get").GetProperty("responses");
        var tarjetas = rutas.GetProperty("/api/configuracion/plan/tarjetas").GetProperty("get").GetProperty("responses");
        var cotizacion = rutas.GetProperty("/api/configuracion/plan/cotizacion").GetProperty("post").GetProperty("responses");
        var checkout = rutas.GetProperty("/api/configuracion/plan/ordenes/{idPublico}/checkout").GetProperty("post").GetProperty("responses");
        var personalizado = rutas.GetProperty("/api/configuracion/plan/personalizado").GetProperty("post").GetProperty("responses");
        var renovacion = rutas.GetProperty("/api/configuracion/plan/renovacion/proyeccion").GetProperty("get").GetProperty("responses");
        var cupones = rutas.GetProperty("/api/plataforma/cupones").GetProperty("get").GetProperty("responses");
        var vouchers = rutas.GetProperty("/api/plataforma/vouchers").GetProperty("get").GetProperty("responses");
        var cuentas = rutas.GetProperty("/api/plataforma/panel/cuentas").GetProperty("get").GetProperty("responses");
        var auditoria = rutas.GetProperty("/api/plataforma/auditoria").GetProperty("get").GetProperty("responses");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(registro.GetProperty("201").ToString(), Does.Contain("ApiResponse"));
            Assert.That(registro.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(ingreso.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(ingreso.GetProperty("202").ToString(), Does.Contain("ApiResponse"));
            Assert.That(descarga.TryGetProperty("200", out _), Is.True);
            Assert.That(descarga.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(descarga.GetProperty("409").ToString(), Does.Contain("ApiResponse"));
            Assert.That(reporte.TryGetProperty("200", out _), Is.True);
            Assert.That(reporte.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(reporte.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(compartido.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(compartido.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(clientes.GetProperty("200").ToString(), Does.Contain("ClienteDetalle"));
            Assert.That(productos.GetProperty("201").ToString(), Does.Contain("ProductoDetalle"));
            Assert.That(series.GetProperty("200").ToString(), Does.Contain("SerieDetalle"));
            Assert.That(comprobantes.GetProperty("201").ToString(), Does.Contain("ComprobanteDetalle"));
            Assert.That(guias.GetProperty("200").ToString(), Does.Contain("GuiaRemisionResumen"));
            Assert.That(webhooks.GetProperty("201").ToString(), Does.Contain("WebhookDetalle"));
            Assert.That(panel.GetProperty("200").ToString(), Does.Contain("PanelEmpresa"));
            Assert.That(tarjetas.GetProperty("200").ToString(), Does.Contain("TarjetaPagoDetalle"));
            Assert.That(cotizacion.GetProperty("200").ToString(), Does.Contain("CotizacionPlan"));
            Assert.That(checkout.GetProperty("200").ToString(), Does.Contain("CheckoutDetalle"));
            Assert.That(personalizado.GetProperty("200").ToString(), Does.Contain("SolicitudPlanPersonalizadoDetalle"));
            Assert.That(renovacion.GetProperty("200").ToString(), Does.Contain("ProyeccionRenovacion"));
            Assert.That(cupones.GetProperty("200").ToString(), Does.Contain("CuponPromocionalDetalle"));
            Assert.That(vouchers.GetProperty("200").ToString(), Does.Contain("VoucherRevision"));
            Assert.That(cuentas.GetProperty("200").ToString(), Does.Contain("CuentaPlataformaDetalle"));
            Assert.That(auditoria.GetProperty("200").ToString(), Does.Contain("RegistroAuditoriaConsulta"));
        }
    }
    /// <summary>La documentación pública describe las respuestas JSON con su envoltura.</summary>
    [Test]
    public async Task Swagger_publico_documenta_respuestas_tipadas()
    {
        var documento = await _client.GetFromJsonAsync<JsonElement>("/swagger/publico-v1/swagger.json");
        var rutas = documento.GetProperty("paths");
        var creacion = rutas.GetProperty("/api/v1/comprobantes").GetProperty("post").GetProperty("responses");
        var guia = rutas.GetProperty("/api/v1/guias-remision/{idPublico}").GetProperty("get").GetProperty("responses");
        var descarga = rutas.GetProperty("/api/v1/comprobantes/{idPublico}/xml").GetProperty("get").GetProperty("responses");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creacion.GetProperty("201").ToString(), Does.Contain("ApiResponse"));
            Assert.That(creacion.GetProperty("400").ToString(), Does.Contain("ApiResponse"));
            Assert.That(guia.GetProperty("200").ToString(), Does.Contain("ApiResponse"));
            Assert.That(guia.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(descarga.TryGetProperty("200", out _), Is.True);
            Assert.That(descarga.GetProperty("404").ToString(), Does.Contain("ApiResponse"));
            Assert.That(descarga.GetProperty("409").ToString(), Does.Contain("ApiResponse"));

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