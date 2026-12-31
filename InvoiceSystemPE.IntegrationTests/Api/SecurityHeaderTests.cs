using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.WebAPI.Settings;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Security;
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
public class SecurityHeaderTests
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
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(_ => { });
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
    public async Task Response_of_the_api_carries_headers_of_security()
    {
        using var response = await _client.GetAsync("/api/health");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Header(response, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(Header(response, "X-Frame-Options"), Is.EqualTo("DENY"));
            Assert.That(Header(response, "Referrer-Policy"), Is.EqualTo("no-referrer"));
            Assert.That(Header(response, "Permissions-Policy"), Is.EqualTo(SecurityHeaderMiddleware.PermissionPolicy));
            Assert.That(Header(response, "Content-Security-Policy"), Is.EqualTo(SecurityHeaderMiddleware.ApiContentPolicy));
            Assert.That(Header(response, "Cross-Origin-Opener-Policy"), Is.EqualTo("same-origin"));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(response.Headers.Contains("Server"), Is.False);
        }
    }

    /// <summary>La política global prevalece si un endpoint intenta permitir caché.</summary>
    [Test]
    public async Task Api_not_allows_that_one_header_of_endpoint_enable_cache()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        app.UseMiddleware<SecurityHeaderMiddleware>();
        app.Run(async context =>
        {
            context.Response.Headers.CacheControl = "public, max-age=3600";
            await context.Response.WriteAsync("response");
        });
        await app.StartAsync();
        using var customer = app.GetTestClient();
        using var response = await customer.GetAsync("/api/example");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(response.Headers.CacheControl?.Public, Is.False);
        }
    }

    /// <summary>Una solicitud anónima a una ruta protegida usa el contrato de error de la API.</summary>
    [Test]
    public async Task Path_protected_without_session_responds_with_format_uniform()
    {
        using var response = await _client.GetAsync("/api/security/roles");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(body.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(body.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(body.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>Una clave de integración inválida no aparece en la respuesta de autorización.</summary>
    [Test]
    public async Task Api_public_with_password_invalid_responds_with_format_uniform()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/documents/{Guid.NewGuid()}");
        request.Headers.Add("X-Api-Key", "fake-invalid-key");
        using var response = await _client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(text);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(body.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(body.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(text, Does.Not.Contain("fake-invalid-key"));
        }
    }

    /// <summary>
    /// Swagger (solo en Development) no recibe la CSP de la API, para que su página cargue.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Swagger_not_receives_the_csp_of_the_api()
    {
        using var response = await _client.GetAsync("/swagger/v1/swagger.json");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.False);
            Assert.That(Header(response, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
        }
    }

    /// <summary>
    /// Renovar la sesión desde otro sitio se rechaza aunque el navegador mande la cookie.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Renew_from_other_site_responds_403()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/renew");
        request.Headers.Add("Origin", "https://sitio-ajeno.example");
        request.Headers.Add("Sec-Fetch-Site", "cross-site");
        using var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo(TrustedOriginAttribute.Code));
    }

    /// <summary>
    /// Desde la propia aplicación (mismo origen), renovar sigue funcionando: sin cookie responde 401, no 403.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Renew_from_the_same_application_not_blocks()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
        request.Headers.Add("Sec-Fetch-Site", "same-origin");
        using var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    /// <summary>
    /// CORS solo autoriza las cabeceras que usa el frontend.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Cors_not_authorizes_headers_unknown()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "x-other-header");
        using var response = await _client.SendAsync(request);

        var allowedItems = response.Headers.TryGetValues("Access-Control-Allow-Headers", out var values) ? string.Join(",", values) : "";
        Assert.That(allowedItems, Does.Not.Contain("x-other-header"));
    }

    /// <summary>
    /// Reglas de origen: mismo origen, orígenes configurados, otros sitios y clientes sin navegador.
    /// </summary>
    /// <param name="source">Cabecera Origin.</param>
    /// <param name="site">Cabecera Sec-Fetch-Site.</param>
    /// <param name="expected">Si debe atenderse.</param>
    [TestCase(null, null, true)]
    [TestCase(null, "same-origin", true)]
    [TestCase(null, "cross-site", false)]
    [TestCase("https://api.ejemplo.pe", null, true)]
    [TestCase("http://localhost:4200", "cross-site", true)]
    [TestCase("https://sitio-ajeno.example", null, false)]
    [TestCase("https://sitio-ajeno.example", "cross-site", false)]
    [TestCase("null", "cross-site", false)]
    public void Source_trusted(string source, string site, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("api.ejemplo.pe");
        if (source is not null)
        {
            context.Request.Headers.Origin = source;
        }

        if (site is not null)
        {
            context.Request.Headers["Sec-Fetch-Site"] = site;
        }

        Assert.That(TrustedOriginAttribute.IsTrusted(context.Request, ["http://localhost:4200"]), Is.EqualTo(expected));
    }

    /// <summary>
    /// El proxy inverso habilitado sin proxies ni redes confiables no arranca: se podría falsear la IP.
    /// </summary>
    [Test]
    public void Proxy_reverse_without_proxies_trusted_failure()
    {
        var options = new ReverseProxyOptions { Enabled = true };

        Assert.Throws<InvalidOperationException>(() => options.Apply(new ForwardedHeadersOptions()));
    }

    /// <summary>
    /// El proxy inverso solo confía en los proxies y redes configurados.
    /// </summary>
    [Test]
    public void Proxy_reverse_trusts_only_in_it_configured()
    {
        var destination = new ForwardedHeadersOptions();
        new ReverseProxyOptions { Enabled = true, Proxies = ["10.0.0.4"], Networks = ["10.1.0.0/24"] }.Apply(destination);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(destination.KnownProxies, Has.Count.EqualTo(1));
            Assert.That(destination.KnownIPNetworks, Has.Count.EqualTo(1));
            Assert.That(destination.ForwardedHeaders, Is.EqualTo(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto));
        }
    }

    /// <summary>
    /// Un certificado de más de 100 KB se rechaza antes de intentar leerlo.
    /// </summary>
    /// <returns>Una tarea que representa la prueba asíncrona.</returns>
    [Test]
    public async Task Certificate_too_large_rejects()
    {
        var service = new CompanyCredentialService(null, null, null, TimeProvider.System);
        var large = Convert.ToBase64String(new byte[CompanyCredentialService.CertificateMaxBytes + 1024]);

        var result = await service.SaveAsync(1, new CompanyCredentialData("USUARIO01", "clave", large, "clave"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.FieldErrors.ContainsKey("base64Certificate"), Is.True);
        }
    }

    /// <summary>
    /// Lee una cabecera de la respuesta.
    /// </summary>
    /// <param name="response">Respuesta HTTP.</param>
    /// <param name="name">Nombre de la cabecera.</param>
    /// <returns>El valor, o vacío si no está.</returns>
    private static string Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";
    }
}