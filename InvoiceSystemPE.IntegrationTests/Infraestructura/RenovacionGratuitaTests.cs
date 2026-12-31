using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica renovaciones cubiertas por una promoción sin pagos ficticios.</summary>
[TestFixture]
public sealed class RenovacionGratuitaTests
{
    /// <summary>Dos procesos solo crean un período gratuito, sin registrar pagos.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Renovacion_gratuita_concurrente_es_unica_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var configuracionRenovacion = new InvoiceSystemPE.Domain.Interfaces.OpcionesTarjetasPago { VersionCondicionesRenovacion = "v1", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de prueba" };
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "titular@example.invalid", Activo = true };
            var usuario = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Activa, ClienteProtegido = "cifrado", TarjetaProtegida = "cifrado", Marca = "Visa", UltimosCuatro = "1234", ClaveIdempotencia = Guid.NewGuid(), AceptadoPor = usuario.IdPublico, AceptadoEl = ahora, VersionCondiciones = "v1" };
            var ordenOrigen = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid() };
            var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
            var origen = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, OrdenCambioSinCobro = ordenOrigen, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Moneda = "PEN", Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value, MaxEmpresas = plan.MaxEmpresas, MaxUsuarios = plan.MaxUsuarios, MaxComprobantesMes = plan.MaxComprobantesMes, PermiteApi = plan.PermiteApi };
            var cupon = new CuponPromocional { Codigo = "GRATIS", Porcentaje = 100, DuracionMeses = 3, VigenteDesde = ahora.AddDays(-1) };
            var redencion = new RedencionCupon { Cuenta = cuenta, Orden = ordenOrigen, Cupon = cupon, Estado = EstadoRedencionCupon.Aplicada, Porcentaje = 100, Descuento = plan.PrecioMensual };
            var autorizacion = new AutorizacionRenovacion { Cuenta = cuenta, TarjetaPago = tarjeta, PeriodoContratado = origen, CodigoPlan = plan.Codigo, Ciclo = origen.Ciclo, Moneda = "PEN", ImporteMaximo = plan.PrecioMensual, VersionCondiciones = "v1", HuellaCondiciones = configuracionRenovacion.HuellaCondicionesRenovacion(), AceptadoPor = usuario.IdPublico, AceptadoEl = ahora };
            db.AddRange(tarjeta, origen, redencion, autorizacion, new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
            await db.SaveChangesAsync();
            var reserva = await new ReservasRenovacionRepository(db, configuracionRenovacion).ReservarAsync(autorizacion.IdPublico, "v1", ahora, TimeSpan.FromDays(30));
            Assert.That(reserva, Is.Not.Null);
            Assert.That(reserva.Importe, Is.Zero);
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var resultados = await Task.WhenAll(new ReservasRenovacionRepository(primero, configuracionRenovacion).AplicarGratuitaAsync(reserva.IdPublico, "v1", ahora), new ReservasRenovacionRepository(segundo, configuracionRenovacion).AplicarGratuitaAsync(reserva.IdPublico, "v1", ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0], Is.Not.Null);
                Assert.That(resultados[1].Id, Is.EqualTo(resultados[0].Id));
                Assert.That((await db.Set<AutorizacionRenovacion>().AsNoTracking().SingleAsync()).PeriodoContratadoId, Is.EqualTo(resultados[0].Id));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.CuentaId == cuenta.Id), Is.EqualTo(2));
                Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Aplica una única renovación gratuita o la rechaza si la autorización fue revocada.</summary>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task Promocion_completa_no_crea_cargo_y_respeta_revocacion(bool revocada, bool personalizada)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var configuracionRenovacion = new InvoiceSystemPE.Domain.Interfaces.OpcionesTarjetasPago { VersionCondicionesRenovacion = "v1", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de prueba" };
        var ahora = DateTime.UtcNow;
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var usuario = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Activo = true };
        var plan = new Plan { Id = 1, Codigo = "BASICO", Nombre = "Básico", PrecioMensual = 39, Activo = true };
        var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Activa, TarjetaProtegida = "cifrado", ClaveIdempotencia = Guid.NewGuid() };
        var ordenOrigen = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid() };
        var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddMonths(1) };
        var origen = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, OrdenCambioSinCobro = ordenOrigen, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Moneda = "PEN", Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value };
        if (personalizada)
        {
            var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = usuario.IdPublico, ClaveIdempotencia = Guid.NewGuid() };
            origen.PropuestaPersonalizada = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, PrecioRenovacion = 39, Moneda = "PEN", Ciclo = origen.Ciclo, MaxEmpresas = 5, AceptadoPor = usuario.IdPublico, AceptadoEl = ahora.AddDays(-1) };
            origen.MaxEmpresas = 5;
        }
        var cupon = new CuponPromocional { Codigo = "GRATIS", Porcentaje = 100, DuracionMeses = 3 };
        var redencion = new RedencionCupon { Cuenta = cuenta, Orden = ordenOrigen, Cupon = cupon, Estado = EstadoRedencionCupon.Aplicada, Porcentaje = 100, Descuento = 39 };
        var autorizacion = new AutorizacionRenovacion { Cuenta = cuenta, TarjetaPago = tarjeta, PeriodoContratado = origen, CodigoPlan = plan.Codigo, Ciclo = origen.Ciclo, Moneda = "PEN", ImporteMaximo = 39, VersionCondiciones = "v1", HuellaCondiciones = configuracionRenovacion.HuellaCondicionesRenovacion(), AceptadoPor = usuario.IdPublico, AceptadoEl = ahora.AddMinutes(-1) };
        db.AddRange(cuenta, usuario, plan, tarjeta, origen, redencion, autorizacion, new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        await db.SaveChangesAsync();
        var repositorio = new ReservasRenovacionRepository(db, configuracionRenovacion);
        var reserva = await repositorio.ReservarAsync(autorizacion.IdPublico, "v1", ahora, TimeSpan.FromDays(31));
        Assert.That(reserva, Is.Not.Null);
        Assert.That(reserva.Importe, Is.Zero);
        if (revocada)
        {
            autorizacion.RevocadaEl = ahora;
            await db.SaveChangesAsync();
        }

        var resultado = await repositorio.AplicarGratuitaAsync(reserva.IdPublico, "v1", ahora);
        Assert.That(resultado is null, Is.EqualTo(revocada));
        if (!revocada)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await repositorio.AplicarGratuitaAsync(reserva.IdPublico, "v1", ahora)).Id, Is.EqualTo(resultado.Id));
                Assert.That(resultado.Inicio, Is.EqualTo(origen.Fin));
                Assert.That(resultado.PropuestaPersonalizadaId, Is.EqualTo(origen.PropuestaPersonalizadaId));
                Assert.That(resultado.MaxEmpresas, Is.EqualTo(origen.MaxEmpresas));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
                Assert.That((await db.Set<AutorizacionRenovacion>().AsNoTracking().SingleAsync()).PeriodoContratadoId, Is.EqualTo(resultado.Id));
            }
            var siguiente = await repositorio.ReservarAsync(autorizacion.IdPublico, "v1", resultado.Inicio.AddMinutes(1), TimeSpan.FromDays(31));
            Assert.That(siguiente, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(siguiente.PeriodoOrigenId, Is.EqualTo(resultado.Id));
                Assert.That(siguiente.Importe, Is.GreaterThanOrEqualTo(0).And.LessThan(plan.PrecioMensual));
                Assert.That(reserva.PeriodoOrigenId, Is.EqualTo(origen.Id));
            }
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }
}