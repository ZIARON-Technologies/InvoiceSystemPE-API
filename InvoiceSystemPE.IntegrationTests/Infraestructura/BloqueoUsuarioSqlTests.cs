using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica la serialización de cambios de seguridad por usuario en SQL Server.</summary>
[TestFixture]
public sealed class BloqueoUsuarioSqlTests
{
    /// <summary>Dos renovaciones HTTP del mismo token no crean sesiones paralelas.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Renovacion_http_concurrente_detecta_reutilizacion()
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
                builder.UseSetting("RateLimit:IntentosAutenticacionPorVentana", "1000");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadena));
                });
            });
            using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
            const string correo = "rotacion@example.invalid";
            const string clave = "ClaveTemporal2027";
            var registro = await cliente.PostAsJsonAsync("/api/auth/registro", new { nombres = "Ana", apellidoPaterno = "Prueba", apellidoMaterno = "Prueba", correo, clave });
            Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            var inicio = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave });
            Assert.That(inicio.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var cookie = inicio.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

            async Task<HttpStatusCode> RenovarAsync()
            {
                using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/auth/renovar");
                solicitud.Headers.Add("Cookie", cookie);
                using var respuesta = await cliente.SendAsync(solicitud);
                return respuesta.StatusCode;
            }

            var resultados = await Task.WhenAll(RenovarAsync(), RenovarAsync()).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x == HttpStatusCode.OK), Is.EqualTo(1));
                Assert.That(resultados.Count(x => x == HttpStatusCode.Unauthorized), Is.EqualTo(1));
            }
            var usuario = await db.Usuarios.SingleAsync(x => x.Correo == correo);
            Assert.That(await db.TokensRefresco.CountAsync(x => x.UsuarioId == usuario.Id && x.RevocadoEl == null), Is.Zero);

            var nuevoInicio = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave });
            Assert.That(nuevoInicio.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            cookie = nuevoInicio.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
            async Task<HttpStatusCode> CerrarAsync()
            {
                using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/auth/cerrar-sesion");
                solicitud.Headers.Add("Cookie", cookie);
                using var respuesta = await cliente.SendAsync(solicitud);
                return respuesta.StatusCode;
            }

            var cierreYRenovacion = await Task.WhenAll(CerrarAsync(), RenovarAsync()).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cierreYRenovacion[0], Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await db.TokensRefresco.CountAsync(x => x.UsuarioId == usuario.Id && x.RevocadoEl == null), Is.Zero);
            }

            var enlace = TokensUnSoloUso.Generar();
            usuario.HashTokenRecuperacionClave = TokensUnSoloUso.Hash(enlace);
            usuario.TokenRecuperacionClaveExpira = DateTime.UtcNow.AddMinutes(10);
            await db.SaveChangesAsync();
            async Task<HttpStatusCode> RestablecerAsync(string claveNueva)
            {
                using var respuesta = await cliente.PostAsJsonAsync("/api/auth/restablecer-clave", new { token = enlace, claveNueva });
                return respuesta.StatusCode;
            }

            var cambios = await Task.WhenAll(RestablecerAsync("PrimeraClave2027"), RestablecerAsync("SegundaClave2027")).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cambios.Count(x => x == HttpStatusCode.NoContent), Is.EqualTo(1));
                Assert.That(cambios.Count(x => x == HttpStatusCode.BadRequest), Is.EqualTo(1));
            }
            var hashFinal = await db.Usuarios.AsNoTracking().Where(x => x.Id == usuario.Id).Select(x => x.PasswordHash).SingleAsync();
            using var scope = fabrica.Services.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IHasherClave>();
            var claveFinal = cambios[0] == HttpStatusCode.NoContent ? "PrimeraClave2027" : "SegundaClave2027";
            Assert.That(hasher.Verificar(hashFinal, claveFinal), Is.True);

            usuario.MfaHabilitado = true;
            var codigos = CodigosRecuperacion.Generar(2);
            db.CodigosRecuperacionMfa.AddRange(codigos.Select(codigo => new CodigoRecuperacionMfa { UsuarioId = usuario.Id, HashCodigo = CodigosRecuperacion.Hash(codigo) }));
            await db.SaveChangesAsync();
            using var inicioMfa = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new { correo, clave = claveFinal });
            Assert.That(inicioMfa.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            var cuerpo = await inicioMfa.Content.ReadFromJsonAsync<JsonElement>();
            var datos = cuerpo.TryGetProperty("value", out var valor) ? valor : cuerpo;
            var desafio = datos.GetProperty("desafio").GetGuid();
            async Task<HttpStatusCode> CompletarMfaAsync(string codigo)
            {
                using var respuesta = await cliente.PostAsJsonAsync("/api/auth/segundo-factor", new { desafio, codigo });
                return respuesta.StatusCode;
            }

            var respuestasMfa = await Task.WhenAll(codigos.Select(CompletarMfaAsync)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(respuestasMfa.Count(x => x == HttpStatusCode.OK), Is.EqualTo(1));
                Assert.That(respuestasMfa.Count(x => x == HttpStatusCode.Unauthorized), Is.EqualTo(1));
                Assert.That(await db.CodigosRecuperacionMfa.CountAsync(x => x.UsuarioId == usuario.Id && x.UsadoEl != null), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Un intervalo TOTP solo se consume una vez aun con peticiones simultáneas.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Intervalo_totp_concurrente_se_consume_una_sola_vez()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var usuario = new Usuario { Correo = "totp@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true, SecretoTotpProtegido = "secreto-ficticio" };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();

            async Task<bool> ConsumirAsync()
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                var registro = await contexto.Usuarios.SingleAsync(x => x.Id == usuario.Id);
                return await new UsuariosRepository(contexto).ConsumirIntervaloTotpAsync(registro, 12345);
            }

            var resultados = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumirAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x), Is.EqualTo(1));
                Assert.That((await db.Usuarios.AsNoTracking().SingleAsync(x => x.Id == usuario.Id)).UltimoIntervaloTotpAceptado, Is.EqualTo(12345));
            }

            db.CodigosRecuperacionMfa.Add(new CodigoRecuperacionMfa { UsuarioId = usuario.Id, HashCodigo = "hash-ficticio" });
            await db.SaveChangesAsync();
            async Task<bool> ConsumirRecuperacionAsync()
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                return await new SeguridadCuentaRepository(contexto).ConsumirCodigoRecuperacionAsync(usuario.Id, "hash-ficticio", DateTime.UtcNow);
            }

            var recuperaciones = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumirRecuperacionAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(recuperaciones.Count(x => x), Is.EqualTo(1));

            var ahora = DateTime.UtcNow;
            var desafio = new DesafioMfa { UsuarioId = usuario.Id, Expira = ahora.AddMinutes(5) };
            var desafioFallos = new DesafioMfa { UsuarioId = usuario.Id, Expira = ahora.AddMinutes(5) };
            db.DesafiosMfa.AddRange(desafio, desafioFallos);
            await db.SaveChangesAsync();
            async Task<bool> ConsumirDesafioAsync(int id, bool fallo)
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                var actual = await contexto.DesafiosMfa.SingleAsync(x => x.Id == id);
                var repo = new SeguridadCuentaRepository(contexto);
                return fallo ? await repo.RegistrarFalloDesafioAsync(actual, ahora, 3) : await repo.ConsumirDesafioAsync(actual, ahora, 3);
            }

            var consumos = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumirDesafioAsync(desafio.Id, false))).WaitAsync(TimeSpan.FromSeconds(20));
            var fallos = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumirDesafioAsync(desafioFallos.Id, true))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(consumos.Count(x => x), Is.EqualTo(1));
                Assert.That(fallos.Count(x => x), Is.EqualTo(3));
            }
            var finalFallos = await db.DesafiosMfa.AsNoTracking().SingleAsync(x => x.Id == desafioFallos.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(finalFallos.Intentos, Is.EqualTo(3));
                Assert.That(finalFallos.ConsumidoEl, Is.Not.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Los intentos simultáneos no sobrescriben los incrementos de otros procesos.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Intentos_simultaneos_no_pierden_incrementos()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var usuario = new Usuario { Correo = "bloqueo@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();

            async Task IncrementarAsync()
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                var registro = await contexto.Usuarios.SingleAsync(x => x.Id == usuario.Id);
                var repositorio = new UsuariosRepository(contexto);
                await repositorio.EjecutarConBloqueoAsync(registro, async () =>
                {
                    registro.IntentosFallidos++;
                    await contexto.SaveChangesAsync();
                    return true;
                });
            }

            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => IncrementarAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            var final = await db.Usuarios.AsNoTracking().SingleAsync(x => x.Id == usuario.Id);
            Assert.That(final.IntentosFallidos, Is.EqualTo(5));

            usuario.HashTokenRecuperacionClave = "hash-ficticio";
            usuario.TokenRecuperacionClaveExpira = DateTime.UtcNow.AddMinutes(5);
            await db.SaveChangesAsync();
            async Task<bool> ConsumirEnlaceAsync()
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                var registro = await contexto.Usuarios.SingleAsync(x => x.Id == usuario.Id);
                return await new UsuariosRepository(contexto).EjecutarConBloqueoAsync(registro, async () =>
                {
                    if (registro.HashTokenRecuperacionClave != "hash-ficticio")
                    {
                        return false;
                    }

                    registro.HashTokenRecuperacionClave = null;
                    await contexto.SaveChangesAsync();
                    return true;
                });
            }

            var resultados = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumirEnlaceAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(resultados.Count(x => x), Is.EqualTo(1));

            var refresco = new TokenRefresco { UsuarioId = usuario.Id, Sesion = Guid.NewGuid(), HashToken = new string('a', 64), Expira = DateTime.UtcNow.AddMinutes(10) };
            db.TokensRefresco.Add(refresco);
            await db.SaveChangesAsync();
            async Task<bool> RotarAsync()
            {
                await using var contexto = new AppDbContext(opciones, new EmpresaActual());
                var repo = new UsuariosRepository(contexto);
                var token = await repo.ObtenerTokenAsync(refresco.HashToken);
                return await repo.EjecutarConBloqueoAsync(token.Usuario, async () =>
                {
                    await repo.RecargarTokenAsync(token);
                    if (token.RevocadoEl is not null)
                    {
                        return false;
                    }

                    token.Revocar(DateTime.UtcNow, InvoiceSystemPE.Common.Enums.MotivoRevocacion.Renovacion);
                    contexto.TokensRefresco.Add(new TokenRefresco { UsuarioId = usuario.Id, Sesion = token.Sesion, HashToken = Guid.NewGuid().ToString("N").PadRight(64, '0'), Expira = token.Expira });
                    await contexto.SaveChangesAsync();
                    return true;
                });
            }

            var rotaciones = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RotarAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rotaciones.Count(x => x), Is.EqualTo(1));
                Assert.That(await db.TokensRefresco.CountAsync(x => x.Sesion == refresco.Sesion && x.RevocadoEl == null), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}