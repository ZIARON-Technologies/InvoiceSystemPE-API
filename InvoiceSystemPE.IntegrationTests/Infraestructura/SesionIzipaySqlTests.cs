using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica restricciones de correlación de sesiones de Izipay en SQL Server.</summary>
[TestFixture]
public sealed class SesionIzipaySqlTests
{
    /// <summary>Una transacción, orden externa e intento no pueden asociarse a más de una sesión.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Correlacion_es_unica_y_no_almacena_token()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            OrdenContratacion Orden() => new() { Cuenta = cuenta, PlanId = plan.Id, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = "Mensual", Importe = 39, ClaveIdempotencia = Guid.NewGuid() };
            var primero = new IntentoPago { Orden = Orden(), Medio = MedioIntentoPago.Izipay, ExpiraEl = DateTime.UtcNow.AddMinutes(10) };
            var segundo = new IntentoPago { Orden = Orden(), Medio = MedioIntentoPago.Izipay, ExpiraEl = DateTime.UtcNow.AddMinutes(10) };
            db.AddRange(primero, segundo);
            await db.SaveChangesAsync();
            db.Set<SesionIzipay>().Add(new SesionIzipay { IntentoPagoId = primero.Id, Transaccion = "transaccion1", NumeroOrden = "orden1", ExpiraEl = DateTime.UtcNow.AddMinutes(10) });
            await db.SaveChangesAsync();
            foreach (var duplicada in new[]
            {
                new SesionIzipay { IntentoPagoId = segundo.Id, Transaccion = "transaccion1", NumeroOrden = "orden2", ExpiraEl = DateTime.UtcNow.AddMinutes(10) },
                new SesionIzipay { IntentoPagoId = segundo.Id, Transaccion = "transaccion2", NumeroOrden = "orden1", ExpiraEl = DateTime.UtcNow.AddMinutes(10) },
                new SesionIzipay { IntentoPagoId = primero.Id, Transaccion = "transaccion3", NumeroOrden = "orden3", ExpiraEl = DateTime.UtcNow.AddMinutes(10) }
            })
            {
                await using var otro = new AppDbContext(opciones, new EmpresaActual());
                otro.Set<SesionIzipay>().Add(duplicada);
                await Assert.ThrowsAsync<DbUpdateException>(async () => await otro.SaveChangesAsync());
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await db.Set<SesionIzipay>().CountAsync(), Is.EqualTo(1));
                Assert.That(typeof(SesionIzipay).GetProperties().Any(x => x.Name.Contains("Token", StringComparison.OrdinalIgnoreCase)), Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>La reserva guarda intento y correlación de forma atómica y rechaza identificadores duplicados.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Reserva_guarda_correlacion_sin_permitir_transacciones_duplicadas()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var planPrueba = await db.Planes.SingleAsync(x => x.Codigo == "PRUEBA");
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var cuentas = new List<Cuenta>();
            var titulares = new List<Usuario>();
            var ordenes = new List<OrdenContratacion>();
            for (var i = 0; i < 2; i++)
            {
                var cuenta = new Cuenta { Nombre = $"Cuenta {i}", CorreoContacto = $"titular{i}@example.invalid", Activo = true };
                var titular = new Usuario { Correo = $"titular{i}@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
                var orden = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = plan.PrecioMensual, ClaveIdempotencia = Guid.NewGuid() };
                db.AddRange(orden, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new Suscripcion { Cuenta = cuenta, Plan = planPrueba, Estado = EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow.AddDays(-1), FinPrueba = DateTime.UtcNow.AddDays(1) });
                cuentas.Add(cuenta);
                titulares.Add(titular);
                ordenes.Add(orden);
            }
            await db.SaveChangesAsync();
            IntentoPago Nuevo(int indice, string transaccion, string numero)
            {
                var vence = DateTime.UtcNow.AddMinutes(10);
                return new IntentoPago { OrdenContratacionId = ordenes[indice].Id, AceptadoPor = titulares[indice].IdPublico, AceptadoEl = DateTime.UtcNow, ExpiraEl = vence, Medio = MedioIntentoPago.Izipay, Estado = EstadoIntentoPago.Preparando, SesionIzipay = new SesionIzipay { Transaccion = transaccion, NumeroOrden = numero, ExpiraEl = vence } };
            }

            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new IntentosPagoRepository(primero).ReservarAsync(cuentas[0].Id, Nuevo(0, "transaccion1", "orden1")), Is.EqualTo(ResultadoReservaPago.Creada));
                Assert.That(await new IntentosPagoRepository(segundo).ReservarAsync(cuentas[1].Id, Nuevo(1, "transaccion1", "orden2")), Is.EqualTo(ResultadoReservaPago.ExisteOtraOrdenPendiente));
                Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.EqualTo(1));
                Assert.That(await db.Set<SesionIzipay>().CountAsync(), Is.EqualTo(1));
            }
            await using var tercero = new AppDbContext(opciones, new EmpresaActual());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new IntentosPagoRepository(tercero).ReservarAsync(cuentas[1].Id, Nuevo(1, "transaccion2", "orden2")), Is.EqualTo(ResultadoReservaPago.Creada));
                Assert.That(await db.Set<SesionIzipay>().CountAsync(), Is.EqualTo(2));
            }
            var intentoPrimero = await db.Set<IntentoPago>().AsNoTracking().SingleAsync(x => x.OrdenContratacionId == ordenes[0].Id);
            var intentoSegundo = await db.Set<IntentoPago>().AsNoTracking().SingleAsync(x => x.OrdenContratacionId == ordenes[1].Id);
            await using var cierreA = new AppDbContext(opciones, new EmpresaActual());
            await using var cierreB = new AppDbContext(opciones, new EmpresaActual());
            var cierres = await Task.WhenAll(
                new IntentosPagoRepository(cierreA).FinalizarSesionIzipayAsync(intentoPrimero.Id, "transaccion1", true),
                new IntentosPagoRepository(cierreB).FinalizarSesionIzipayAsync(intentoPrimero.Id, "transaccion1", false)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cierres.Count(x => x), Is.EqualTo(1));
                Assert.That(await new IntentosPagoRepository(cierreA).FinalizarSesionIzipayAsync(intentoPrimero.Id, "transaccion1", true), Is.False);
                Assert.That(await new IntentosPagoRepository(cierreB).FinalizarSesionIzipayAsync(intentoSegundo.Id, "transaccion1", true), Is.False);
                Assert.That(await new IntentosPagoRepository(cierreB).FinalizarSesionIzipayAsync(intentoSegundo.Id, "transaccion2", false), Is.True);
            }
            var segundoGuardado = await db.Set<IntentoPago>().AsNoTracking().SingleAsync(x => x.Id == intentoSegundo.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(segundoGuardado.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
                Assert.That(segundoGuardado.ReferenciaProveedor, Is.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}