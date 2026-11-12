using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Registro, inicio de sesión, renovación con la cookie y cierre de sesión contra la API en memoria
/// (base de datos en memoria de EF Core; la búsqueda con intercalación de SQL Server se prueba aparte).
/// </summary>
[TestFixture]
public class AuthEndpointsTests
{
    private const string Clave = "Factura2027";

    private WebApplicationFactory<WebAPI.Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        var baseDatos = $"auth-{Guid.NewGuid()}";
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        // https: la cookie de sesión es Secure y no viajaría por http.
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static object Registro(string correo) => new { nombres = "Wilmer", apellidos = "Gómez", correo, clave = Clave };

    [Test]
    public async Task Registro_renovacion_y_cierre_de_sesion()
    {
        var registro = await _client.PostAsJsonAsync("/api/auth/registro", Registro("flujo@ejemplo.pe"));
        Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var cookie = registro.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.StartWith("isp_sesion=").And.Contain("httponly").IgnoreCase.And.Contain("path=/api/auth").IgnoreCase);
        var sesion = await registro.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(sesion.TryGetProperty("tokenRefresco", out _), Is.False, "El token de refresco solo va en la cookie.");
        Assert.That(sesion.GetProperty("usuario").GetProperty("correo").GetString(), Is.EqualTo("flujo@ejemplo.pe"));

        using var empresas = new HttpRequestMessage(HttpMethod.Get, "/api/empresas");
        empresas.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
        var listado = await _client.SendAsync(empresas);
        Assert.That(listado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await listado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("total").GetInt32(), Is.Zero);

        var renovada = await _client.PostAsync("/api/auth/renovar", null);
        Assert.That(renovada.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var cierre = await _client.PostAsync("/api/auth/cerrar-sesion", null);
        Assert.That(cierre.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var sinSesion = await _client.PostAsync("/api/auth/renovar", null);
        Assert.That(sinSesion.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Iniciar_sesion_y_errores_en_lenguaje_claro()
    {
        await _client.PostAsJsonAsync("/api/auth/registro", Registro("login@ejemplo.pe"));

        var correcto = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "LOGIN@ejemplo.pe", clave = Clave });
        var incorrecto = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "login@ejemplo.pe", clave = "Otra2027" });
        var duplicado = await _client.PostAsJsonAsync("/api/auth/registro", Registro("login@ejemplo.pe"));
        var invalido = await _client.PostAsJsonAsync("/api/auth/registro", new { nombres = "W", apellidos = "G", correo = "no-es-correo", clave = "123" });

        Assert.Multiple(async () =>
        {
            Assert.That(correcto.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(incorrecto.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await incorrecto.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString(),
                Is.EqualTo("El correo o la contraseña no son correctos."));
            Assert.That(duplicado.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(invalido.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var errores = (await invalido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.That(errores.TryGetProperty("correo", out _) && errores.TryGetProperty("clave", out _), Is.True);
        });
    }

    [Test]
    public async Task Las_empresas_exigen_sesion()
    {
        var respuesta = await _client.GetAsync("/api/empresas");

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Los_catalogos_exigen_sesion_por_la_politica_global()
    {
        var respuesta = await _client.GetAsync("/api/catalogos/01");

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}