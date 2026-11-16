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
        var sesion = await Json(registro);
        Assert.That(sesion.TryGetProperty("tokenRefresco", out _), Is.False, "El token de refresco solo va en la cookie.");
        Assert.That(sesion.GetProperty("usuario").GetProperty("correo").GetString(), Is.EqualTo("flujo@ejemplo.pe"));

        using var empresas = new HttpRequestMessage(HttpMethod.Get, "/api/empresas");
        empresas.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
        var listado = await _client.SendAsync(empresas);
        Assert.That(listado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await Json(listado)).GetProperty("total").GetInt32(), Is.Zero);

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
            Assert.That((await Json(incorrecto)).GetProperty("message").GetString(),
                Is.EqualTo("El correo o la contraseña no son correctos."));
            Assert.That(duplicado.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(invalido.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var errores = Errores(await Json(invalido));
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

    [Test]
    public async Task Iniciar_sesion_en_otro_navegador_cierra_la_sesion_del_primero()
    {
        var registro = await _client.PostAsJsonAsync("/api/auth/registro", Registro("unica@ejemplo.pe"));
        var tokenPrimero = (await Json(registro)).GetProperty("accessToken").GetString();

        // Otro navegador: otro cliente, con sus propias cookies.
        using var otroNavegador = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var segundo = await otroNavegador.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "unica@ejemplo.pe", clave = Clave });
        var tokenSegundo = (await Json(segundo)).GetProperty("accessToken").GetString();

        var conElPrimero = await GetConToken("/api/empresas", tokenPrimero);
        var conElSegundo = await GetConToken("/api/empresas", tokenSegundo);
        var renovarPrimero = await _client.PostAsync("/api/auth/renovar", null);

        Assert.Multiple(async () =>
        {
            Assert.That(conElPrimero.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(conElPrimero)).GetProperty("errorCode").GetString(), Is.EqualTo("sesion-reemplazada"));
            Assert.That(conElSegundo.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(renovarPrimero.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(renovarPrimero)).GetProperty("errorCode").GetString(), Is.EqualTo("sesion-reemplazada"));
        });
    }

    [Test]
    public async Task Si_la_empresa_de_la_pantalla_no_es_la_de_la_sesion_no_ejecuta_nada()
    {
        using var navegador = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var registro = await navegador.PostAsJsonAsync("/api/auth/registro", Registro("pestanas@ejemplo.pe"));
        var token = (await Json(registro)).GetProperty("accessToken").GetString();

        var sinEmpresa = await GetConToken("/api/empresas", token, empresaEnPantalla: string.Empty);
        var otraEmpresa = await GetConToken("/api/empresas", token, empresaEnPantalla: Guid.NewGuid().ToString());

        Assert.Multiple(async () =>
        {
            Assert.That(sinEmpresa.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(otraEmpresa.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That((await Json(otraEmpresa)).GetProperty("errorCode").GetString(), Is.EqualTo("empresa-cambiada"));
        });
    }

    private async Task<HttpResponseMessage> GetConToken(string ruta, string? token, string? empresaEnPantalla = null)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (empresaEnPantalla is not null)
        {
            peticion.Headers.TryAddWithoutValidation("X-Empresa", empresaEnPantalla);
        }

        return await _client.SendAsync(peticion);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage respuesta)
    {
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return contenido.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && contenido.TryGetProperty("value", out var valor)
            ? valor
            : contenido;
    }

    private static JsonElement Errores(JsonElement respuesta) => respuesta.TryGetProperty("metadata", out var metadata)
        ? metadata
        : respuesta.GetProperty("errors");
}
