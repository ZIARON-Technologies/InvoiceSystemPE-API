using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.WebAPI.Configuracion;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Net;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Cabeceras de seguridad, CORS restringido, protección de la cookie contra otros sitios y límites de tamaño.
/// </summary>
[TestFixture]
public class CabecerasSeguridadTests
{
    /// <summary>API en memoria.</summary>
    private WebApplicationFactory<WebAPI.Program> _factory = null;

    /// <summary>Cliente HTTP de la API en memoria.</summary>
    private HttpClient _client = null;

    /// <summary>
    /// Levanta la API en memoria.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(b => b.UseSetting("Database:CargarCatalogosAlIniciar", "false"));
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// Libera la API en memoria.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>
    /// Toda respuesta de la API lleva las cabeceras de seguridad, sin caché y sin revelar el servidor.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Respuesta_de_la_api_lleva_cabeceras_de_seguridad()
    {
        using var respuesta = await _client.GetAsync("/api/health");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Cabecera(respuesta, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(Cabecera(respuesta, "X-Frame-Options"), Is.EqualTo("DENY"));
            Assert.That(Cabecera(respuesta, "Referrer-Policy"), Is.EqualTo("no-referrer"));
            Assert.That(Cabecera(respuesta, "Permissions-Policy"), Is.EqualTo(CabecerasSeguridadMiddleware.PoliticaPermisos));
            Assert.That(Cabecera(respuesta, "Content-Security-Policy"), Is.EqualTo(CabecerasSeguridadMiddleware.PoliticaContenidoApi));
            Assert.That(Cabecera(respuesta, "Cross-Origin-Opener-Policy"), Is.EqualTo("same-origin"));
            Assert.That(respuesta.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(respuesta.Headers.Contains("Server"), Is.False);
        }
    }

    /// <summary>La política global prevalece si un endpoint intenta permitir caché.</summary>
    [Test]
    public async Task Api_no_permite_que_una_cabecera_de_endpoint_habilite_cache()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        app.UseMiddleware<CabecerasSeguridadMiddleware>();
        app.Run(async contexto =>
        {
            contexto.Response.Headers.CacheControl = "public, max-age=3600";
            await contexto.Response.WriteAsync("respuesta");
        });
        await app.StartAsync();
        using var cliente = app.GetTestClient();
        using var respuesta = await cliente.GetAsync("/api/ejemplo");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(respuesta.Headers.CacheControl?.Public, Is.False);
        }
    }

    /// <summary>Una solicitud anónima a una ruta protegida usa el contrato de error de la API.</summary>
    [Test]
    public async Task Ruta_protegida_sin_sesion_responde_con_formato_uniforme()
    {
        using var respuesta = await _client.GetAsync("/api/seguridad/perfiles");
        using var cuerpo = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(cuerpo.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(cuerpo.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(cuerpo.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>Una clave de integración inválida no aparece en la respuesta de autorización.</summary>
    [Test]
    public async Task Api_publica_con_clave_invalida_responde_con_formato_uniforme()
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/comprobantes/{Guid.NewGuid()}");
        solicitud.Headers.Add("X-Api-Key", "clave-ficticia-invalida");
        using var respuesta = await _client.SendAsync(solicitud);
        var texto = await respuesta.Content.ReadAsStringAsync();
        using var cuerpo = JsonDocument.Parse(texto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(cuerpo.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(cuerpo.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(texto, Does.Not.Contain("clave-ficticia-invalida"));
        }
    }

    /// <summary>
    /// Swagger (solo en Development) no recibe la CSP de la API, para que su página cargue.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Swagger_no_recibe_la_csp_de_la_api()
    {
        using var respuesta = await _client.GetAsync("/swagger/v1/swagger.json");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(respuesta.Headers.Contains("Content-Security-Policy"), Is.False);
            Assert.That(Cabecera(respuesta, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
        }
    }

    /// <summary>
    /// Renovar la sesión desde otro sitio se rechaza aunque el navegador mande la cookie.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Renovar_desde_otro_sitio_responde_403()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/auth/renovar");
        peticion.Headers.Add("Origin", "https://sitio-ajeno.example");
        peticion.Headers.Add("Sec-Fetch-Site", "cross-site");
        using var respuesta = await _client.SendAsync(peticion);

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var cuerpo = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.That(cuerpo.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo(OrigenConfiableAttribute.Codigo));
    }

    /// <summary>
    /// Desde la propia aplicación (mismo origen), renovar sigue funcionando: sin cookie responde 401, no 403.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Renovar_desde_la_misma_aplicacion_no_se_bloquea()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/auth/cerrar-sesion");
        peticion.Headers.Add("Sec-Fetch-Site", "same-origin");
        using var respuesta = await _client.SendAsync(peticion);

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    /// <summary>
    /// CORS solo autoriza las cabeceras que usa el frontend.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Cors_no_autoriza_cabeceras_desconocidas()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        peticion.Headers.Add("Origin", "http://localhost:4200");
        peticion.Headers.Add("Access-Control-Request-Method", "POST");
        peticion.Headers.Add("Access-Control-Request-Headers", "x-otra-cabecera");
        using var respuesta = await _client.SendAsync(peticion);

        var permitidas = respuesta.Headers.TryGetValues("Access-Control-Allow-Headers", out var valores) ? string.Join(",", valores) : "";
        Assert.That(permitidas, Does.Not.Contain("x-otra-cabecera"));
    }

    /// <summary>
    /// Reglas de origen: mismo origen, orígenes configurados, otros sitios y clientes sin navegador.
    /// </summary>
    /// <param name="origen">Cabecera Origin.</param>
    /// <param name="sitio">Cabecera Sec-Fetch-Site.</param>
    /// <param name="esperado">Si debe atenderse.</param>
    [TestCase(null, null, true)]
    [TestCase(null, "same-origin", true)]
    [TestCase(null, "cross-site", false)]
    [TestCase("https://api.ejemplo.pe", null, true)]
    [TestCase("http://localhost:4200", "cross-site", true)]
    [TestCase("https://sitio-ajeno.example", null, false)]
    [TestCase("https://sitio-ajeno.example", "cross-site", false)]
    [TestCase("null", "cross-site", false)]
    public void Origen_confiable(string origen, string sitio, bool esperado)
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Scheme = "https";
        contexto.Request.Host = new HostString("api.ejemplo.pe");
        if (origen is not null)
        {
            contexto.Request.Headers.Origin = origen;
        }

        if (sitio is not null)
        {
            contexto.Request.Headers["Sec-Fetch-Site"] = sitio;
        }

        Assert.That(OrigenConfiableAttribute.EsConfiable(contexto.Request, ["http://localhost:4200"]), Is.EqualTo(esperado));
    }

    /// <summary>
    /// El proxy inverso habilitado sin proxies ni redes confiables no arranca: se podría falsear la IP.
    /// </summary>
    [Test]
    public void Proxy_inverso_sin_proxies_confiables_falla()
    {
        var opciones = new OpcionesProxyInverso { Habilitado = true };

        Assert.Throws<InvalidOperationException>(() => opciones.Aplicar(new ForwardedHeadersOptions()));
    }

    /// <summary>
    /// El proxy inverso solo confía en los proxies y redes configurados.
    /// </summary>
    [Test]
    public void Proxy_inverso_confia_solo_en_lo_configurado()
    {
        var destino = new ForwardedHeadersOptions();
        new OpcionesProxyInverso { Habilitado = true, Proxies = ["10.0.0.4"], Redes = ["10.1.0.0/24"] }.Aplicar(destino);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(destino.KnownProxies, Has.Count.EqualTo(1));
            Assert.That(destino.KnownIPNetworks, Has.Count.EqualTo(1));
            Assert.That(destino.ForwardedHeaders, Is.EqualTo(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto));
        }
    }

    /// <summary>
    /// Un certificado de más de 100 KB se rechaza antes de intentar leerlo.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Certificado_demasiado_grande_se_rechaza()
    {
        var servicio = new CredencialesEmpresaService(null, null, null, TimeProvider.System);
        var grande = Convert.ToBase64String(new byte[CredencialesEmpresaService.BytesMaximosCertificado + 1024]);

        var resultado = await servicio.GuardarAsync(1, new DatosCredencialEmpresa("USUARIO01", "clave", grande, "clave"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.FieldErrors.ContainsKey("certificadoBase64"), Is.True);
        }
    }

    /// <summary>
    /// Lee una cabecera de la respuesta.
    /// </summary>
    /// <param name="respuesta">Respuesta HTTP.</param>
    /// <param name="nombre">Nombre de la cabecera.</param>
    /// <returns>El valor, o vacío si no está.</returns>
    private static string Cabecera(HttpResponseMessage respuesta, string nombre)
    {
        return respuesta.Headers.TryGetValues(nombre, out var valores) ? string.Join(",", valores) : "";
    }
}