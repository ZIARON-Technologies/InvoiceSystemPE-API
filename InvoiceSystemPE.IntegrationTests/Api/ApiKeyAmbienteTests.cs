using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica la autenticación real de API keys frente al ambiente y estado de la empresa.</summary>
[TestFixture]
public sealed class ApiKeyAmbienteTests
{
    /// <summary>El uso de la clave se confirma en SQL y la revocación impide la siguiente solicitud.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Clave_revocada_deja_de_funcionar_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadena));
                });
            });
            using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            using var scope = fabrica.Services.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IHasherClave>();
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var empresa = new Empresa { Cuenta = cuenta, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Ambiente = AmbienteSunat.Beta, Activo = true };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "PRO");
            var clave = "isp_test_abcdef1234_clave-ficticia-para-prueba";
            var apiKey = new ApiKey { Cuenta = cuenta, Empresa = empresa, Nombre = "Integración", Prefijo = "abcdef1234", HashClave = hasher.Generar(clave), Ambiente = AmbienteApiKey.Prueba, PermiteConsulta = true };
            db.AddRange(apiKey, new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-1), FechaFin = DateTime.UtcNow.AddDays(1) });
            await db.SaveChangesAsync();
            cliente.DefaultRequestHeaders.Add("X-Api-Key", clave);
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await cliente.GetAsync($"/api/v1/comprobantes/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That((await db.ApiKeys.AsNoTracking().SingleAsync(x => x.Id == apiKey.Id)).UltimoUso, Is.Not.Null);
            }
            plan.PermiteApi = false;
            await db.SaveChangesAsync();
            Assert.That((await cliente.GetAsync($"/api/v1/comprobantes/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            plan.PermiteApi = true;
            await db.SaveChangesAsync();
            apiKey.Revocada = true;
            await db.SaveChangesAsync();
            Assert.That((await cliente.GetAsync($"/api/v1/comprobantes/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>Dos claves autenticadas tienen cuotas independientes aunque compartan IP.</summary>
    [Test]
    public async Task Limite_por_integracion_no_revela_ni_comparte_la_clave()
    {
        var baseDatos = $"cuotas-{Guid.NewGuid()}";
        await using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("RateLimit:SolicitudesApiIntegracionPorVentana", "1");
            builder.UseSetting("RateLimit:SolicitudesGeneralesPorVentana", "100");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(baseDatos));
            });
        });

        var primera = "isp_test_abcdef1234_clave_ficticia-para-prueba";
        var segunda = "isp_test_abcdef5678_clave_ficticia-para-prueba";
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IHasherClave>();
            var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
            db.Cuentas.Add(cuenta);
            db.Empresas.Add(new Empresa { Id = 1, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Ambiente = AmbienteSunat.Beta, Activo = true });
            db.Planes.Add(new Plan { Id = 1, Codigo = "PRO", Nombre = "Pro", Descripcion = "Prueba", PermiteApi = true });
            db.Suscripciones.Add(new Suscripcion { CuentaId = 1, PlanId = 1, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-1), FechaFin = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.AddRange(new ApiKey { CuentaId = 1, EmpresaId = 1, Nombre = "Uno", Prefijo = "abcdef1234", HashClave = hasher.Generar(primera), Ambiente = AmbienteApiKey.Prueba, PermiteConsulta = true }, new ApiKey { CuentaId = 1, EmpresaId = 1, Nombre = "Dos", Prefijo = "abcdef5678", HashClave = hasher.Generar(segunda), Ambiente = AmbienteApiKey.Prueba, PermiteConsulta = true });
            await db.SaveChangesAsync();
        }

        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        async Task<HttpResponseMessage> Consultar(string clave)
        {
            using var solicitud = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/comprobantes/{Guid.NewGuid()}");
            solicitud.Headers.Add("X-Api-Key", clave);
            return await cliente.SendAsync(solicitud);
        }

        using var primerUso = await Consultar(primera);
        using var exceso = await Consultar(primera);
        using var otraClave = await Consultar(segunda);
        using var errorLimite = JsonDocument.Parse(await exceso.Content.ReadAsStringAsync());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primerUso.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(exceso.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(otraClave.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await exceso.Content.ReadAsStringAsync(), Does.Not.Contain(primera));
            Assert.That(errorLimite.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(errorLimite.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("429"));
            Assert.That(errorLimite.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }

        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var suscripcion = await db.Suscripciones.SingleAsync();
            suscripcion.Estado = EstadoSuscripcion.Prueba;
            suscripcion.FinPrueba = DateTime.UtcNow.AddDays(1);
            await db.SaveChangesAsync();
        }

        using var consultaEnPrueba = await Consultar(segunda);
        Assert.That(consultaEnPrueba.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>Cada acción pública HTTP declara el permiso correspondiente al método.</summary>
    [Test]
    public void Acciones_publicas_declaran_permiso_de_consulta_o_emision()
    {
        var controladores = typeof(WebAPI.Program).Assembly.GetTypes().Where(x => x.IsClass && !x.IsAbstract && x.Namespace?.StartsWith("InvoiceSystemPE.WebAPI.Publico.V1", StringComparison.Ordinal) == true && typeof(ControllerBase).IsAssignableFrom(x)).ToArray();
        Assert.That(controladores, Is.Not.Empty);
        foreach (var controlador in controladores)
        {
            var acciones = controlador.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Where(x => x.GetCustomAttributes<HttpMethodAttribute>().Any());
            foreach (var accion in acciones)
            {
                var metodos = accion.GetCustomAttributes<HttpMethodAttribute>().SelectMany(x => x.HttpMethods).ToArray();
                Assert.That(metodos, Is.Not.Empty, $"{controlador.Name}.{accion.Name}");
                Assert.That(metodos.All(x => x is "GET" or "POST"), Is.True, $"Define la política para {controlador.Name}.{accion.Name}");
                var esperado = metodos.All(x => x == "GET") ? PermisosApiPublica.Consulta : PermisosApiPublica.Emision;
                Assert.That(accion.GetCustomAttributes<AuthorizeAttribute>().Any(x => x.Policy == esperado), Is.True, $"Falta {esperado} en {controlador.Name}.{accion.Name}");
            }
        }
    }

    private sealed class AlmacenFalso : IAlmacenamientoArchivos
    {
        public Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(System.Text.Encoding.UTF8.GetBytes(ruta));
        }
    }

    private sealed class PdfFalso : IGeneradorPdfComprobante
    {
        public byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato, byte[] logo = null)
        {
            return System.Text.Encoding.UTF8.GetBytes($"pdf-{empresa.Id}");
        }
    }

    /// <summary>La clave de una empresa no permite consultar ni descargar comprobantes de otra empresa de la misma cuenta.</summary>
    [TestCase("")]
    [TestCase("/xml")]
    [TestCase("/cdr")]
    [TestCase("/pdf")]
    public async Task Documentos_se_aislan_por_empresa_en_la_api_publica(string recurso)
    {
        var baseDatos = $"aislamiento-{Guid.NewGuid()}";
        await using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(baseDatos));
                services.RemoveAll<IAlmacenamientoArchivos>();
                services.AddSingleton<IAlmacenamientoArchivos, AlmacenFalso>();
                services.RemoveAll<IGeneradorPdfComprobante>();
                services.AddSingleton<IGeneradorPdfComprobante, PdfFalso>();
            });
        });

        var clave = "isp_test_abcdef1234_clave_ficticia-para-prueba";
        var propio = Guid.NewGuid();
        var ajeno = Guid.NewGuid();
        var datosGuia = new DatosGuiaRemision { Tipo = TipoGuiaRemision.Remitente, Serie = "T001", ClaveIdempotencia = "solicitud-guia" };
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IHasherClave>();
            var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
            db.Cuentas.Add(cuenta);
            db.Empresas.AddRange(
                new Empresa { Id = 1, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa 1", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Ambiente = AmbienteSunat.Beta, Activo = true },
                new Empresa { Id = 2, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312956", RazonSocial = "Empresa 2", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Ambiente = AmbienteSunat.Beta, Activo = true });
            db.Planes.Add(new Plan { Id = 1, Codigo = "PRO", Nombre = "Pro", Descripcion = "Prueba", PermiteApi = true });
            db.Suscripciones.Add(new Suscripcion { CuentaId = 1, PlanId = 1, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-1), FechaFin = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.Add(new ApiKey { CuentaId = 1, EmpresaId = 1, Nombre = "Integración", Prefijo = "abcdef1234", HashClave = hasher.Generar(clave), Ambiente = AmbienteApiKey.Prueba, PermiteConsulta = true, PermiteEmision = true });
            db.Comprobantes.AddRange(
                new Comprobante { IdPublico = propio, EmpresaId = 1, TipoDocumento = "01", Serie = "F001", Numero = 1, ClienteTipoDocumento = "6", ClienteNumeroDocumento = "20131312955", ClienteNombre = "Cliente", MontoEnLetras = "CERO SOLES", RutaXml = "propio.xml", RutaCdr = "propio.zip" },
                new Comprobante { IdPublico = ajeno, EmpresaId = 2, TipoDocumento = "01", Serie = "F001", Numero = 1, ClienteTipoDocumento = "6", ClienteNumeroDocumento = "20131312955", ClienteNombre = "Cliente", MontoEnLetras = "CERO SOLES", RutaXml = "ajeno.xml", RutaCdr = "ajeno.zip" });
            db.Set<GuiaRemision>().Add(new GuiaRemision { EmpresaId = 1, Tipo = TipoGuiaRemision.Remitente, Serie = "T001", Numero = 1, ClaveIdempotencia = datosGuia.ClaveIdempotencia, HuellaIdempotencia = RequestFingerprint.Calculate(datosGuia), DestinatarioTipoDocumento = "6", DestinatarioNumeroDocumento = "20131312955", DestinatarioNombre = "Cliente", DireccionPartida = "Partida", DireccionLlegada = "Llegada", UbigeoPartida = "150101", UbigeoLlegada = "150101", MotivoTraslado = "01", ModalidadTransporte = "02", UnidadPeso = "KGM" });
            await db.SaveChangesAsync();
        }

        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        cliente.DefaultRequestHeaders.Add("X-Api-Key", clave);
        using var respuestaPropia = await cliente.GetAsync($"/api/v1/comprobantes/{propio}{recurso}");
        using var respuestaAjena = await cliente.GetAsync($"/api/v1/comprobantes/{ajeno}{recurso}");

        using var duplicada = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/comprobantes/{propio}{recurso}");
        duplicada.Headers.TryAddWithoutValidation("X-Api-Key", [clave, clave]);
        using var respuestaDuplicada = await cliente.SendAsync(duplicada);

        using var sobredimensionada = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/comprobantes/{propio}{recurso}");
        sobredimensionada.Headers.TryAddWithoutValidation("X-Api-Key", new string('a', 257));
        using var respuestaSobredimensionada = await cliente.SendAsync(sobredimensionada);
        using var sinClaveGuia = await cliente.PostAsync("/api/v1/guias-remision", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        var errorGuia = await sinClaveGuia.Content.ReadAsStringAsync();
        using var errorGuiaJson = JsonDocument.Parse(errorGuia);
        using var guiaRepetida = await cliente.PostAsJsonAsync("/api/v1/guias-remision", datosGuia);
        using var guiaDistinta = await cliente.PostAsJsonAsync("/api/v1/guias-remision", datosGuia with { Observaciones = "Datos distintos" });
        using var conflictoGuia = JsonDocument.Parse(await guiaDistinta.Content.ReadAsStringAsync());

        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var llave = await db.ApiKeys.SingleAsync();
            llave.PermiteEmision = false;
            await db.SaveChangesAsync();
        }

        using var emisionSinPermiso = await cliente.PostAsync("/api/v1/comprobantes", null);
        using var guiaSinPermiso = await cliente.PostAsync("/api/v1/guias-remision", null);
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var llave = await db.ApiKeys.SingleAsync();
            llave.PermiteConsulta = false;
            llave.PermiteEmision = true;
            await db.SaveChangesAsync();
        }

        using var consultaSinPermiso = await cliente.GetAsync($"/api/v1/comprobantes/{propio}{recurso}");
        using var guiaSinConsulta = await cliente.GetAsync($"/api/v1/guias-remision/{Guid.NewGuid()}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuestaPropia.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(respuestaAjena.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(respuestaDuplicada.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(respuestaSobredimensionada.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(sinClaveGuia.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(errorGuia, Does.Contain("claveIdempotencia"));
            Assert.That(errorGuiaJson.RootElement.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
            Assert.That(errorGuiaJson.RootElement.GetProperty("messageCodes").GetProperty("claveIdempotencia")[0].GetString(), Is.EqualTo("PublicApi.GuideIdempotencyRequired"));
            Assert.That(guiaRepetida.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(guiaDistinta.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(conflictoGuia.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(conflictoGuia.RootElement.GetProperty("message").GetString(), Is.Not.Empty);
            Assert.That(conflictoGuia.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("409"));
            Assert.That(emisionSinPermiso.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(guiaSinPermiso.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(consultaSinPermiso.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(guiaSinConsulta.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }
    }

    /// <summary>La clave solo funciona si empresa, cuenta y ambiente corresponden a su integración.</summary>
    [TestCase(AmbienteApiKey.Prueba, AmbienteSunat.Beta, true, true, HttpStatusCode.NotFound)]
    [TestCase(AmbienteApiKey.Prueba, AmbienteSunat.Produccion, true, true, HttpStatusCode.Unauthorized)]
    [TestCase(AmbienteApiKey.Produccion, AmbienteSunat.Beta, true, true, HttpStatusCode.Unauthorized)]
    [TestCase(AmbienteApiKey.Produccion, AmbienteSunat.Produccion, true, true, HttpStatusCode.NotFound)]
    [TestCase(AmbienteApiKey.Prueba, AmbienteSunat.Beta, false, true, HttpStatusCode.Unauthorized)]
    [TestCase(AmbienteApiKey.Prueba, AmbienteSunat.Beta, true, false, HttpStatusCode.Unauthorized)]
    public async Task Clave_se_valida_contra_su_empresa(AmbienteApiKey ambienteClave, AmbienteSunat ambienteEmpresa, bool empresaActiva, bool cuentaActiva, HttpStatusCode esperado)
    {
        var baseDatos = $"apikey-{Guid.NewGuid()}";
        await using var fabrica = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(baseDatos));
            });
        });

        var tipoClave = ambienteClave == AmbienteApiKey.Prueba ? "test" : "live";
        var clave = $"isp_{tipoClave}_abcdef1234_clave-ficticia-para-prueba";
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IHasherClave>();
            var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta de prueba", CorreoContacto = "prueba@example.invalid", Activo = cuentaActiva };
            var empresa = new Empresa { Id = 1, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa de prueba", Direccion = "Av. Prueba 123", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101", Ambiente = ambienteEmpresa, Activo = empresaActiva };
            var plan = new Plan { Id = 1, Codigo = "PRO", Nombre = "Pro", Descripcion = "Prueba", PermiteApi = true };
            db.Cuentas.Add(cuenta);
            db.Empresas.Add(empresa);
            db.Planes.Add(plan);
            db.Suscripciones.Add(new Suscripcion { CuentaId = 1, PlanId = 1, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-1), FechaFin = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.Add(new ApiKey { CuentaId = 1, EmpresaId = 1, Nombre = "Integración", Prefijo = "abcdef1234", HashClave = hasher.Generar(clave), Ambiente = ambienteClave, PermiteConsulta = true, PermiteEmision = true });
            await db.SaveChangesAsync();
        }

        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        cliente.DefaultRequestHeaders.Add("X-Api-Key", clave);
        using var respuesta = await cliente.GetAsync($"/api/v1/comprobantes/{Guid.NewGuid()}");

        Assert.That(respuesta.StatusCode, Is.EqualTo(esperado));
    }
}