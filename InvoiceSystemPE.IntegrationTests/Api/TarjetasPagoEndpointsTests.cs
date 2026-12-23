using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba los controles HTTP del registro de tarjetas de prueba.</summary>
[TestFixture]
public sealed class TarjetasPagoEndpointsTests
{
    /// <summary>El registro exige sesión, empresa propia y confirmación reciente de contraseña.</summary>
    [Test]
    public async Task Registro_exige_reautenticacion_y_no_expone_referencias()
    {
        var nombreBase = $"tarjetas-{Guid.NewGuid()}";
        var pasarela = new PasarelaPrueba();
        await using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.ConfigureServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<AppDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                servicios.AddDbContext<AppDbContext>(opciones => opciones.UseInMemoryDatabase(nombreBase));
                servicios.RemoveAll<IPasarelaTarjetas>();
                servicios.AddSingleton<IPasarelaTarjetas>(pasarela);
                servicios.RemoveAll<OpcionesTarjetasPago>();
                servicios.AddSingleton(new OpcionesTarjetasPago { VersionCondiciones = "prueba-1", UrlCondiciones = "https://ejemplo.invalid/condiciones", TextoCondiciones = "Condiciones de prueba" });
            });
        });
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Planes.Add(new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", Descripcion = "Prueba", MaxEmpresas = 1, MaxUsuarios = 2, MaxComprobantesMes = 50 });
            db.Ubigeos.Add(new Ubigeo { Codigo = "150122", Departamento = "LIMA", Provincia = "LIMA", Distrito = "MIRAFLORES" });
            await db.SaveChangesAsync();
        }

        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var solicitud = new { claveIdempotencia = Guid.NewGuid(), aceptaCondiciones = true, versionCondiciones = "prueba-1", huellaCondiciones = new OpcionesTarjetasPago { TextoCondiciones = "Condiciones de prueba" }.HuellaCondiciones(), token = "tkn_test_ficticio", contacto = new { nombres = "Ana", apellidos = "Prueba", correo = "ana@example.invalid", direccion = "Dirección", ciudad = "Lima", codigoPais = "PE", telefono = "999999999" } };
        var anonimo = await cliente.PostAsJsonAsync("/api/configuracion/plan/tarjetas", solicitud);
        Assert.That(anonimo.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var clave = "Prueba2027!";
        var registro = await cliente.PostAsJsonAsync("/api/auth/registro", new { nombres = "Ana", apellidoPaterno = "Prueba", apellidoMaterno = "Prueba", correo = "ana@example.invalid", clave });
        Assert.That(registro.IsSuccessStatusCode, Is.True);
        var sesion = await Valor(await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "ana@example.invalid", clave }));
        Token(cliente, sesion);
        var empresa = await Valor(await cliente.PostAsJsonAsync("/api/empresas", new { ruc = "20131312955", razonSocial = "Empresa Prueba", direccion = "Dirección", ubigeo = "150122" }));
        sesion = await Valor(await cliente.PostAsJsonAsync("/api/auth/empresa", new { idPublico = empresa.GetProperty("idPublico").GetGuid() }));
        Token(cliente, sesion);

        var condiciones = await cliente.GetAsync("/api/configuracion/plan/tarjetas/condiciones");
        Assert.That(condiciones.Headers.CacheControl?.NoStore, Is.True);
        var condicionesPublicadas = await Valor(condiciones);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(condicionesPublicadas.GetProperty("version").GetString(), Is.EqualTo("prueba-1"));
            Assert.That(condicionesPublicadas.GetProperty("texto").GetString(), Is.EqualTo("Condiciones de prueba"));
            Assert.That(condicionesPublicadas.GetProperty("huella").GetString(), Is.EqualTo(solicitud.huellaCondiciones));
        }
        var sinReautenticar = await cliente.PostAsJsonAsync("/api/configuracion/plan/tarjetas", solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinReautenticar.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(pasarela.Creaciones, Is.Zero);
        }
        sesion = await Valor(await cliente.PostAsJsonAsync("/api/perfil/seguridad/reautenticar", new { clave }));
        Token(cliente, sesion);
        var condicionesAnteriores = new { solicitud.claveIdempotencia, solicitud.aceptaCondiciones, solicitud.versionCondiciones, huellaCondiciones = new string('0', 64), solicitud.token, solicitud.contacto };
        var rechazada = await cliente.PostAsJsonAsync("/api/configuracion/plan/tarjetas", condicionesAnteriores);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(rechazada.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(pasarela.Creaciones, Is.Zero);
        }
        var respuesta = await cliente.PostAsJsonAsync("/api/configuracion/plan/tarjetas", solicitud);
        var contenido = await respuesta.Content.ReadAsStringAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(respuesta.Headers.CacheControl?.NoStore, Is.True);
            Assert.That(contenido, Does.Not.Contain("cus_test_ficticio").And.Not.Contain("crd_test_ficticia").And.Not.Contain("tkn_test_ficticio"));
            Assert.That(pasarela.Creaciones, Is.EqualTo(1));
        }

        var tarjetaId = (await Valor(respuesta)).GetProperty("id").GetGuid();
        var consulta = await cliente.GetAsync($"/api/configuracion/plan/tarjetas/{tarjetaId}/aceptacion");
        Assert.That(consulta.Headers.CacheControl?.NoStore, Is.True);
        var aceptacion = await Valor(consulta);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(aceptacion.GetProperty("texto").GetString(), Is.EqualTo("Condiciones de prueba"));
            Assert.That(aceptacion.GetProperty("huella").GetString(), Is.EqualTo(solicitud.huellaCondiciones));
            Assert.That(await consulta.Content.ReadAsStringAsync(), Does.Not.Contain("cus_test_ficticio").And.Not.Contain("crd_test_ficticia"));
            Assert.That((await cliente.GetAsync($"/api/configuracion/plan/tarjetas/{Guid.NewGuid()}/aceptacion")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }
    }

    private static async Task<JsonElement> Valor(HttpResponseMessage respuesta)
    {
        Assert.That(respuesta.IsSuccessStatusCode, Is.True, await respuesta.Content.ReadAsStringAsync());
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("value", out var valor) ? valor : json;
    }

    private static void Token(HttpClient cliente, JsonElement sesion)
    {
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
    }

    private sealed class PasarelaPrueba : IPasarelaTarjetas
    {
        public int Creaciones { get; private set; }

        public bool Disponible()
        {
            return true;
        }

        public Task<string> CrearClienteAsync(DatosClientePasarela datos, CancellationToken cancellationToken = default)
        {
            return Task.FromResult("cus_test_ficticio");
        }

        public Task<TarjetaPasarela> CrearTarjetaAsync(string clienteId, string tokenTemporal, CancellationToken cancellationToken = default)
        {
            Creaciones++;
            return Task.FromResult(new TarjetaPasarela("crd_test_ficticia", clienteId, "Visa", "1234"));
        }

        public Task EliminarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<TarjetaPasarela> ConsultarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new TarjetaPasarela(tarjetaId, "cus_test_ficticio", "Visa", "1234"));
        }
    }
}