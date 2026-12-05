using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Correo;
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

/// <summary>
/// Registro, inicio de sesión, renovación con la cookie y cierre de sesión contra la API en memoria
/// (base de datos en memoria de EF Core; la búsqueda con intercalación de SQL Server se prueba aparte).
/// </summary>
[TestFixture]
public class AuthEndpointsTests
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Clave = "Factura2027";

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
        var baseDatos = $"auth-{Guid.NewGuid()}";
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            // La suite abre varias sesiones desde la misma IP simulada; no debe activar el límite de producción.
            builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        // https: la cookie de sesión es Secure y no viajaría por http.
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SembrarCatalogo(_factory);
    }

    /// <summary>Crea el catálogo en la base aislada usada por los flujos de registro.</summary>
    private static void SembrarCatalogo(WebApplicationFactory<WebAPI.Program> fabrica)
    {
        using var scope = fabrica.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    /// <summary>El registro toma la duración configurada y el límite vigente del plan almacenado.</summary>
    [Test]
    public async Task Registro_usa_el_catalogo_y_la_duracion_configurada()
    {
        var baseDatos = $"registro-configurado-{Guid.NewGuid()}";
        using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("Prueba:DuracionDias", "12");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SembrarCatalogo(fabrica);
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var plan = await db.Planes.SingleAsync(p => p.Codigo == "PRUEBA");
            plan.MaxComprobantesMes = 45;
            await db.SaveChangesAsync();
        }

        using var respuesta = await cliente.PostAsJsonAsync("/api/auth/registro", Registro("plan-configurado@ejemplo.pe"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var lectura = fabrica.Services.CreateScope();
        var contexto = lectura.ServiceProvider.GetRequiredService<AppDbContext>();
        var suscripcion = await contexto.Suscripciones.Include(x => x.Plan).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(suscripcion.Plan.Codigo, Is.EqualTo("PRUEBA"));
            Assert.That(suscripcion.LimitePruebaComprobantes, Is.EqualTo(45));
            Assert.That(suscripcion.FinPrueba, Is.EqualTo(suscripcion.FechaInicio.AddDays(12)));
        }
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
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static object Registro(string correo)
    {
        return new
        {
            nombres = "Wilmer",
            apellidoPaterno = "Gomez",
            apellidoMaterno = "Prado",
            correo,
            clave = Clave
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Registro_no_abre_sesion_y_el_inicio_explicito_permite_renovar_y_cerrar()
    {
        var registro = await _client.PostAsJsonAsync("/api/auth/registro", Registro("flujo@ejemplo.pe"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(registro.Headers.Contains("Set-Cookie"), Is.False, "Crear una cuenta no debe crear una sesión.");
        }

        var inicio = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "flujo@ejemplo.pe",
            clave = Clave
        });
        var cookie = inicio.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.StartWith("isp_sesion=").And.Contain("httponly").IgnoreCase.And.Contain("path=/api/auth").IgnoreCase);
        var sesion = await Json(inicio);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sesion.TryGetProperty("tokenRefresco", out _), Is.False, "El token de refresco solo va en la cookie.");
            Assert.That(sesion.GetProperty("usuario").GetProperty("correo").GetString(), Is.EqualTo("flujo@ejemplo.pe"));
        }

        using var empresas = new HttpRequestMessage(HttpMethod.Get, "/api/empresas");
        empresas.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
        var listado = await _client.SendAsync(empresas);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(listado)).GetProperty("total").GetInt32(), Is.Zero);
        }

        var renovada = await _client.PostAsync("/api/auth/renovar", null);
        Assert.That(renovada.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var cierre = await _client.PostAsync("/api/auth/cerrar-sesion", null);
        Assert.That(cierre.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var sinSesion = await _client.PostAsync("/api/auth/renovar", null);
        Assert.That(sinSesion.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>El cierre revoca solo la sesión correspondiente aunque se permitan sesiones simultáneas.</summary>
    [Test]
    public async Task Cerrar_sesion_invalida_el_token_aun_con_sesiones_multiples()
    {
        using var fabrica = Fabrica(new CorreoPrueba(), ("Sesion:SesionUnica", "false"));
        using var primero = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var segundo = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SembrarCatalogo(fabrica);
        Assert.That((await primero.PostAsJsonAsync("/api/auth/registro", Registro("sesiones@ejemplo.pe"))).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var tokenPrimero = (await Json(await primero.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "sesiones@ejemplo.pe", clave = Clave }))).GetProperty("accessToken").GetString();
        var tokenSegundo = (await Json(await segundo.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo = "sesiones@ejemplo.pe", clave = Clave }))).GetProperty("accessToken").GetString();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await GetConToken(primero, "/api/empresas", tokenPrimero)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await GetConToken(segundo, "/api/empresas", tokenSegundo)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await primero.PostAsync("/api/auth/cerrar-sesion", null)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await GetConToken(primero, "/api/empresas", tokenPrimero)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await GetConToken(segundo, "/api/empresas", tokenSegundo)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var usuario = await db.Usuarios.SingleAsync(x => x.Correo == "sesiones@ejemplo.pe");
            usuario.Activo = false;
            await db.SaveChangesAsync();
        }

        Assert.That((await GetConToken(segundo, "/api/empresas", tokenSegundo)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_y_errores_en_lenguaje_claro()
    {
        await _client.PostAsJsonAsync("/api/auth/registro", Registro("login@ejemplo.pe"));

        var correcto = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "LOGIN@ejemplo.pe",
            clave = Clave
        });
        var incorrecto = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "login@ejemplo.pe",
            clave = "Otra2027"
        });
        var duplicado = await _client.PostAsJsonAsync("/api/auth/registro", Registro("login@ejemplo.pe"));
        var invalido = await _client.PostAsJsonAsync("/api/auth/registro", new
        {
            nombres = "W",
            apellidoPaterno = "G",
            apellidoMaterno = "Prado",
            correo = "no-es-correo",
            clave = "123"
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(correcto.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(incorrecto.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(incorrecto)).GetProperty("message").GetString(),
                Is.EqualTo("El correo o la contraseña no son correctos."));
            Assert.That(duplicado.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(invalido.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var errores = Errores(await Json(invalido));
            Assert.That(errores.TryGetProperty("correo", out _) && errores.TryGetProperty("clave", out _), Is.True);
        }
    }

    /// <summary>
    /// Confirma y recupera una cuenta por los endpoints anónimos sin revelar tokens ni depender de correo real.
    /// </summary>
    [Test]
    public async Task Confirmacion_y_recuperacion_consumen_enlaces_de_un_solo_uso()
    {
        var correoPrueba = new CorreoPrueba();
        var baseDatos = $"correo-{Guid.NewGuid()}";
        using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("Correo:RequiereConfirmacion", "true");
            builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IServicioCorreo>();
                services.AddSingleton<IServicioCorreo>(correoPrueba);
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var correo = "enlaces@ejemplo.pe";
        SembrarCatalogo(fabrica);
        var registro = await cliente.PostAsJsonAsync("/api/auth/registro", Registro(correo));
        var sinConfirmar = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var confirmar = await cliente.PostAsJsonAsync("/api/auth/confirmar-correo", new { token = correoPrueba.TokenConfirmacion });
        var confirmarOtraVez = await cliente.PostAsJsonAsync("/api/auth/confirmar-correo", new { token = correoPrueba.TokenConfirmacion });
        var inicio = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var tokenAnterior = (await Json(inicio)).GetProperty("accessToken").GetString();
        var solicitar = await cliente.PostAsJsonAsync("/api/auth/recuperar-clave", new { correo });
        var cambiar = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave", new { token = correoPrueba.TokenRecuperacion, claveNueva = "NuevaClave2027" });
        var sesionRevocada = await GetConToken(cliente, "/api/empresas", tokenAnterior);
        var anterior = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var nueva = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = "NuevaClave2027" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(correoPrueba.TokenConfirmacion, Is.Not.Empty);
            Assert.That(sinConfirmar.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(confirmar.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(confirmarOtraVez.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(inicio.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(solicitar.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(correoPrueba.TokenRecuperacion, Is.Not.Empty);
            Assert.That(cambiar.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(sesionRevocada.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(anterior.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(nueva.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// Verificación en dos pasos de punta a punta: activar con el QR, iniciar sesión con desafío (202 sin cookie),
    /// entrar con un código de recuperación, recuperar la contraseña con código por correo y desactivar.
    /// </summary>
    [Test]
    public async Task Verificacion_en_dos_pasos_de_punta_a_punta()
    {
        var correoPrueba = new CorreoPrueba();
        var baseDatos = $"mfa-{Guid.NewGuid()}";
        using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IServicioCorreo>();
                services.AddSingleton<IServicioCorreo>(correoPrueba);
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var correo = "mfa@ejemplo.pe";
        SembrarCatalogo(fabrica);
        await cliente.PostAsJsonAsync("/api/auth/registro", Registro(correo));
        var token = (await Json(await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave }))).GetProperty("accessToken").GetString();

        var iniciar = await Json(await Enviar(cliente, "/api/perfil/seguridad/mfa/iniciar", token, new { }));
        var secreto = iniciar.GetProperty("claveManual").GetString().Replace(" ", "");
        var confirmar = await Enviar(cliente, "/api/perfil/seguridad/mfa/confirmar", token,
            new { codigo = InvoiceSystemPE.Application.Autenticacion.Totp.CalcularCodigo(secreto, DateTime.UtcNow) });
        var codigos = (await Json(confirmar)).GetProperty("codigos").EnumerateArray().Select(c => c.GetString()).ToList();
        using var consultaEstado = new HttpRequestMessage(HttpMethod.Get, "/api/perfil/seguridad");
        consultaEstado.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var estado = await Json(await cliente.SendAsync(consultaEstado));

        var paso1 = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var desafio = await Json(paso1);
        var incorrecto = await cliente.PostAsJsonAsync("/api/auth/segundo-factor", new { desafio = desafio.GetProperty("desafio").GetGuid(), codigo = "AAAAA-AAAAA" });
        var paso2 = await cliente.PostAsJsonAsync("/api/auth/segundo-factor", new { desafio = desafio.GetProperty("desafio").GetGuid(), codigo = codigos[0] });
        var tokenNuevo = (await Json(paso2)).GetProperty("accessToken").GetString();

        var pedirCodigo = await cliente.PostAsJsonAsync("/api/auth/recuperar-clave/codigo", new { correo });
        var restablecer = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave/codigo", new { correo, codigo = correoPrueba.CodigoRecuperacion, claveNueva = "NuevaClave2027" });
        var conClaveNueva = await Json(await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = "NuevaClave2027" }));
        var sesionFinal = await Json(await cliente.PostAsJsonAsync("/api/auth/segundo-factor", new { desafio = conClaveNueva.GetProperty("desafio").GetGuid(), codigo = codigos[1] }));
        var desactivar = await Enviar(cliente, "/api/perfil/seguridad/mfa/desactivar", sesionFinal.GetProperty("accessToken").GetString(),
            new { claveActual = "NuevaClave2027", codigo = codigos[2] });
        var sinMfa = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = "NuevaClave2027" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(iniciar.GetProperty("uriOtpauth").GetString(), Does.StartWith("otpauth://totp/"));
            Assert.That(iniciar.GetProperty("qrPng").GetString(), Does.StartWith("data:image/png;base64,iVBOR"));
            Assert.That(confirmar.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(codigos, Has.Count.EqualTo(10));
            Assert.That(estado.GetProperty("mfaHabilitado").GetBoolean(), Is.True);
            Assert.That(paso1.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(paso1.Headers.Contains("Set-Cookie"), Is.False, "La contraseña sola no abre sesión.");
            Assert.That(desafio.GetProperty("requiereSegundoFactor").GetBoolean(), Is.True);
            Assert.That(desafio.TryGetProperty("accessToken", out _), Is.False);
            Assert.That(incorrecto.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(paso2.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(paso2.Headers.Contains("Set-Cookie"), Is.True);
            Assert.That(tokenNuevo, Is.Not.Empty);
            Assert.That(pedirCodigo.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(restablecer.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(conClaveNueva.GetProperty("requiereSegundoFactor").GetBoolean(), Is.True, "Recuperar la contraseña no apaga la verificación en dos pasos.");
            Assert.That(desactivar.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(sinMfa.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// Confirmar el correo con el código de 6 dígitos (alternativa al enlace) y ver la actividad de la cuenta.
    /// </summary>
    [Test]
    public async Task Confirmar_el_correo_con_codigo_y_ver_la_actividad()
    {
        var correoPrueba = new CorreoPrueba();
        using var fabrica = Fabrica(correoPrueba, ("Correo:RequiereConfirmacion", "true"));
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var correo = "codigo@ejemplo.pe";
        SembrarCatalogo(fabrica);
        await cliente.PostAsJsonAsync("/api/auth/registro", Registro(correo));

        var sinConfirmar = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var pedir = await cliente.PostAsJsonAsync("/api/auth/reenviar-confirmacion/codigo", new { correo });
        var errado = await cliente.PostAsJsonAsync("/api/auth/confirmar-correo/codigo", new { correo, codigo = correoPrueba.CodigoConfirmacion == "000000" ? "111111" : "000000" });
        var confirmar = await cliente.PostAsJsonAsync("/api/auth/confirmar-correo/codigo", new { correo, codigo = correoPrueba.CodigoConfirmacion });
        var inicio = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = Clave });
        var token = (await Json(inicio)).GetProperty("accessToken").GetString();
        var actividad = await GetConToken(cliente, "/api/perfil/seguridad/actividad", token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinConfirmar.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(CodigoError(await Json(sinConfirmar)), Is.EqualTo("correo-sin-confirmar"));
            Assert.That(pedir.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(errado.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(confirmar.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(inicio.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(actividad.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(actividad)).EnumerateArray().Select(e => e.GetProperty("accion").GetString()),
                Does.Contain("cuenta.correo-confirmado").And.Contain("cuenta.sesion-iniciada"));
        }
    }

    /// <summary>Código del error: <c>errorCode</c> si la respuesta va envuelta, o la extensión <c>codigo</c> del ProblemDetails.</summary>
    private static string CodigoError(JsonElement respuesta)
    {
        return respuesta.TryGetProperty("errorCode", out var codigo) ? codigo.GetString() : respuesta.GetProperty("codigo").GetString();
    }

    /// <summary>API en memoria con un correo de prueba y opciones propias.</summary>
    private static WebApplicationFactory<WebAPI.Program> Fabrica(CorreoPrueba correoPrueba, params (string Clave, string Valor)[] opciones)
    {
        var baseDatos = $"auth-{Guid.NewGuid()}";
        return new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "10000");
            foreach (var (clave, valor) in opciones)
            {
                builder.UseSetting(clave, valor);
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IServicioCorreo>();
                services.AddSingleton<IServicioCorreo>(correoPrueba);
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
    }

    /// <summary>GET con token de acceso.</summary>
    private static async Task<HttpResponseMessage> GetConToken(HttpClient cliente, string ruta, string token)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await cliente.SendAsync(peticion);
    }

    /// <summary>POST con token de acceso.</summary>
    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string ruta, string token, object cuerpo)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, ruta) { Content = JsonContent.Create(cuerpo) };
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await cliente.SendAsync(peticion);
    }

    /// <summary>
    /// Limita las solicitudes anónimas de recuperación para impedir abuso y enumeración de cuentas.
    /// </summary>
    [Test]
    public async Task Recuperar_clave_limita_las_solicitudes_anonimas()
    {
        var baseDatos = $"limite-correo-{Guid.NewGuid()}";
        using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("RateLimit:SolicitudesGeneralesPorVentana", "10000");
            builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "1");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var primera = await cliente.PostAsJsonAsync("/api/auth/recuperar-clave", new { correo = "nadie@ejemplo.pe" });
        var segunda = await cliente.PostAsJsonAsync("/api/auth/recuperar-clave", new { correo = "nadie@ejemplo.pe" });
        using var limite = JsonDocument.Parse(await segunda.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(segunda.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(limite.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(limite.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("429"));
            Assert.That(limite.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>
    /// Devuelve la misma aceptación aunque el correo no exista para no revelar qué cuentas están registradas.
    /// </summary>
    [Test]
    public async Task Recuperar_clave_no_revela_si_el_correo_esta_registrado()
    {
        var correoRegistrado = "existente@ejemplo.pe";
        await _client.PostAsJsonAsync("/api/auth/registro", Registro(correoRegistrado));

        var existente = await _client.PostAsJsonAsync("/api/auth/recuperar-clave", new { correo = correoRegistrado });
        var inexistente = await _client.PostAsJsonAsync("/api/auth/recuperar-clave", new { correo = "ausente@ejemplo.pe" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(existente.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(inexistente.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(existente.Content.Headers.ContentLength, Is.EqualTo(inexistente.Content.Headers.ContentLength));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Las_empresas_exigen_sesion()
    {
        var respuesta = await _client.GetAsync("/api/empresas");

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Los_catalogos_exigen_sesion_por_la_politica_global()
    {
        var respuesta = await _client.GetAsync("/api/catalogos/01");

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_en_otro_navegador_cierra_la_sesion_del_primero()
    {
        await _client.PostAsJsonAsync("/api/auth/registro", Registro("unica@ejemplo.pe"));
        var primero = await _client.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "unica@ejemplo.pe",
            clave = Clave
        });
        var tokenPrimero = (await Json(primero)).GetProperty("accessToken").GetString();

        // Otro navegador: otro cliente, con sus propias cookies.
        using var otroNavegador = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var segundo = await otroNavegador.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "unica@ejemplo.pe",
            clave = Clave
        });
        var tokenSegundo = (await Json(segundo)).GetProperty("accessToken").GetString();

        var conElPrimero = await GetConToken("/api/empresas", tokenPrimero);
        var conElSegundo = await GetConToken("/api/empresas", tokenSegundo);
        var renovarPrimero = await _client.PostAsync("/api/auth/renovar", null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(conElPrimero.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(conElPrimero)).GetProperty("errorCode").GetString(), Is.EqualTo("sesion-reemplazada"));
            Assert.That(conElSegundo.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(renovarPrimero.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(renovarPrimero)).GetProperty("errorCode").GetString(), Is.EqualTo("sesion-reemplazada"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Si_la_empresa_de_la_pantalla_no_es_la_de_la_sesion_no_ejecuta_nada()
    {
        using var navegador = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await navegador.PostAsJsonAsync("/api/auth/registro", Registro("pestanas@ejemplo.pe"));
        var inicio = await navegador.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "pestanas@ejemplo.pe",
            clave = Clave
        });
        var token = (await Json(inicio)).GetProperty("accessToken").GetString();

        var sinEmpresa = await GetConToken("/api/empresas", token, empresaEnPantalla: string.Empty);
        var otraEmpresa = await GetConToken("/api/empresas", token, empresaEnPantalla: Guid.NewGuid().ToString());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinEmpresa.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(otraEmpresa.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That((await Json(otraEmpresa)).GetProperty("errorCode").GetString(), Is.EqualTo("empresa-cambiada"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <param name="empresaEnPantalla">Valor de entrada 'empresaEnPantalla'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<HttpResponseMessage> GetConToken(string ruta, string token, string empresaEnPantalla = null)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (empresaEnPantalla is not null)
        {
            peticion.Headers.TryAddWithoutValidation("X-Empresa", empresaEnPantalla);
        }

        return await _client.SendAsync(peticion);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static async Task<JsonElement> Json(HttpResponseMessage respuesta)
    {
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        return contenido.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && contenido.TryGetProperty("value", out var valor)
            ? valor
            : contenido;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static JsonElement Errores(JsonElement respuesta)
    {
        return respuesta.TryGetProperty("metadata", out var metadata)
        ? metadata
        : respuesta.GetProperty("errors");
    }

    /// <summary>Proveedor aislado para capturar los tokens y códigos de la prueba HTTP.</summary>
    private sealed class CorreoPrueba : IServicioCorreo
    {
        /// <inheritdoc />
        public bool Disponible => true;

        /// <summary>Mensajes enviados.</summary>
        public List<MensajeCorreo> Enviados { get; } = [];

        /// <summary>Último token de confirmación enviado.</summary>
        public string TokenConfirmacion => Enviados.OfType<CorreoConfirmacion>().LastOrDefault()?.Token;

        /// <summary>Último token de recuperación enviado.</summary>
        public string TokenRecuperacion => Enviados.OfType<CorreoRestablecimientoClave>().LastOrDefault()?.Token;

        /// <summary>Último código corto de recuperación enviado.</summary>
        public string CodigoRecuperacion => Enviados.OfType<CorreoCodigo>().LastOrDefault(c => c.Proposito == PropositoCodigoVerificacion.RecuperacionClave)?.Codigo;

        /// <summary>Último código para confirmar el correo.</summary>
        public string CodigoConfirmacion => Enviados.OfType<CorreoCodigo>().LastOrDefault(c => c.Proposito == PropositoCodigoVerificacion.ConfirmacionCorreo)?.Codigo;

        /// <inheritdoc />
        public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default)
        {
            lock (Enviados)
            {
                Enviados.Add(mensaje);
            }

            return Task.CompletedTask;
        }
    }
}