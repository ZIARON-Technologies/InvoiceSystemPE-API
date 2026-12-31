using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Prueba la exclusión mutua de autorizaciones en SQL Server LocalDB temporal.</summary>
[TestFixture]
public sealed class RenovacionAutorizacionSqlTests
{
    /// <summary>Solo se permite una autorización y se coordina la revocación con la deshabilitación de la tarjeta.</summary>
    [TestCase(false)]
    [TestCase(true)]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Autorizacion_y_revocacion_respetan_el_bloqueo_de_cuenta(bool personalizada)
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var configuracionRenovacion = new InvoiceSystemPE.Domain.Interfaces.OpcionesTarjetasPago { VersionCondicionesRenovacion = "prueba", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de prueba" };
            var textoCondiciones = System.Text.Encoding.UTF8.GetBytes(configuracionRenovacion.TextoCondicionesRenovacion);
            var ahora = DateTime.UtcNow;
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "titular@example.invalid", Activo = true };
            var usuario = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
            var tarjeta = new TarjetaPago { Cuenta = cuenta, ClaveIdempotencia = Guid.NewGuid(), AceptadoPor = usuario.IdPublico, AceptadoEl = ahora, VersionCondiciones = "prueba", Estado = EstadoTarjetaPago.Activa, ClienteProtegido = "cifrado-cliente", TarjetaProtegida = "cifrado-tarjeta", Marca = "Visa", UltimosCuatro = "1234" };
            var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
            var orden = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = 0, ClaveIdempotencia = Guid.NewGuid() };
            var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, OrdenCambioSinCobro = orden, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Importe = 0, Moneda = "PEN", Inicio = ahora.AddDays(-1), Fin = ahora.AddDays(29), MaxEmpresas = plan.MaxEmpresas, MaxUsuarios = plan.MaxUsuarios, MaxComprobantesMes = plan.MaxComprobantesMes, PermiteApi = plan.PermiteApi };
            var precio = personalizada ? 140 : plan.PrecioMensual;
            if (personalizada)
            {
                var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, ClaveIdempotencia = Guid.NewGuid(), SolicitadoPor = usuario.IdPublico, Empresas = 5, Usuarios = 3, ComprobantesMensuales = 1000 };
                periodo.PropuestaPersonalizada = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 100, PrecioRenovacion = precio, Moneda = "PEN", Ciclo = periodo.Ciclo, MaxEmpresas = 5, MaxUsuarios = 3, MaxComprobantes = 1000, PermiteApi = true, Condiciones = "Condiciones de prueba", VenceEl = ahora.AddDays(1), CreadoEl = ahora.AddDays(-1), CreadoPor = Guid.NewGuid(), Version = 1, AceptadoPor = usuario.IdPublico, AceptadoEl = ahora.AddMinutes(-1) };
                periodo.MaxEmpresas = 5;
                periodo.MaxUsuarios = 3;
                periodo.MaxComprobantesMes = 1000;
                periodo.PermiteApi = true;
            }
            db.AddRange(tarjeta, periodo);
            await db.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());

            var autorizaciones = await Task.WhenAll(new AutorizacionesRenovacionRepository(primero).RegistrarAsync(cuenta.Id, tarjeta.IdPublico, usuario.IdPublico, plan.Codigo, CicloFacturacion.Mensual.ToString(), precio, "PEN", "prueba", ahora, textoCondiciones, configuracionRenovacion.HuellaCondicionesRenovacion(), configuracionRenovacion.UrlCondicionesRenovacion), new AutorizacionesRenovacionRepository(segundo).RegistrarAsync(cuenta.Id, tarjeta.IdPublico, usuario.IdPublico, plan.Codigo, CicloFacturacion.Mensual.ToString(), precio, "PEN", "prueba", ahora, textoCondiciones, configuracionRenovacion.HuellaCondicionesRenovacion(), configuracionRenovacion.UrlCondicionesRenovacion)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(autorizaciones.Count(x => x is not null), Is.EqualTo(1));
                Assert.That(await db.Set<AutorizacionRenovacion>().CountAsync(x => x.CuentaId == cuenta.Id && x.RevocadaEl == null), Is.EqualTo(1));
            }
            var autorizacion = autorizaciones.Single(x => x is not null);
            await using var reservaA = new AppDbContext(opciones, new EmpresaActual());
            await using var reservaB = new AppDbContext(opciones, new EmpresaActual());
            var reservas = await Task.WhenAll(new ReservasRenovacionRepository(reservaA, configuracionRenovacion).ReservarAsync(autorizacion.IdPublico, "prueba", ahora, TimeSpan.FromDays(30)), new ReservasRenovacionRepository(reservaB, configuracionRenovacion).ReservarAsync(autorizacion.IdPublico, "prueba", ahora, TimeSpan.FromDays(30))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservas[0], Is.Not.Null);
                Assert.That(reservas[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservas[0].Id, Is.EqualTo(reservas[1].Id));
                Assert.That(await db.Set<ReservaRenovacion>().CountAsync(x => x.PeriodoOrigenId == periodo.Id), Is.EqualTo(1));
            }
            await using var intentoA = new AppDbContext(opciones, new EmpresaActual());
            await using var intentoB = new AppDbContext(opciones, new EmpresaActual());
            var intentos = await Task.WhenAll(new ReservasRenovacionRepository(intentoA, configuracionRenovacion).PrepararIntentoAsync(reservas[0].IdPublico, "prueba", ahora), new ReservasRenovacionRepository(intentoB, configuracionRenovacion).PrepararIntentoAsync(reservas[0].IdPublico, "prueba", ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(intentos.Count(x => x.Creado), Is.EqualTo(1));
                Assert.That(intentos[0].Intento.Id, Is.EqualTo(intentos[1].Intento.Id));
            }
            await using var consulta = new AppDbContext(opciones, new EmpresaActual());
            var candidatos = await new ReservasRenovacionRepository(consulta, configuracionRenovacion).ListarCandidatosAsync(0, 10, "prueba", ahora, TimeSpan.FromDays(30));
            Assert.That(candidatos.Select(x => x.AutorizacionId), Does.Contain(autorizacion.IdPublico));
            await using var envioA = new AppDbContext(opciones, new EmpresaActual());
            await using var envioB = new AppDbContext(opciones, new EmpresaActual());
            var envios = await Task.WhenAll(new ReservasRenovacionRepository(envioA, configuracionRenovacion).TomarParaEnvioAsync(reservas[0].IdPublico, "prueba", ahora), new ReservasRenovacionRepository(envioB, configuracionRenovacion).TomarParaEnvioAsync(reservas[0].IdPublico, "prueba", ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(envios.Count(x => x is not null), Is.EqualTo(1));
                Assert.That((await new ReservasRenovacionRepository(consulta, configuracionRenovacion).ListarCandidatosAsync(0, 10, "prueba", ahora, TimeSpan.FromDays(30))), Is.Empty);
            }

            await using var tercero = new AppDbContext(opciones, new EmpresaActual());
            await using var cuarto = new AppDbContext(opciones, new EmpresaActual());
            var revocar = new AutorizacionesRenovacionRepository(tercero).RevocarAsync(cuenta.Id, usuario.IdPublico, ahora);
            var desactivar = new TarjetasPagoRepository(cuarto).DeshabilitarAsync(cuenta.Id, tarjeta.IdPublico, ahora);
            await Task.WhenAll((Task)revocar, desactivar).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await revocar).Revocada, Is.True);
                Assert.That((await revocar).CargoPendiente, Is.True);
                Assert.That(await db.Set<AutorizacionRenovacion>().CountAsync(x => x.CuentaId == cuenta.Id && x.RevocadaEl == null), Is.Zero);
                Assert.That(await db.Auditorias.CountAsync(x => x.CuentaId == cuenta.Id && x.Accion == "suscripcion.renovacion.autorizar"), Is.EqualTo(1));
                Assert.That(await db.Auditorias.CountAsync(x => x.CuentaId == cuenta.Id && x.Accion == "suscripcion.renovacion.revocar"), Is.EqualTo(1));
            }

            var segundaTarjeta = new TarjetaPago { CuentaId = cuenta.Id, ClaveIdempotencia = Guid.NewGuid(), AceptadoPor = usuario.IdPublico, AceptadoEl = ahora, VersionCondiciones = "prueba", Estado = EstadoTarjetaPago.Activa, ClienteProtegido = "cifrado-cliente", TarjetaProtegida = "cifrado-tarjeta", Marca = "Visa", UltimosCuatro = "1234" };
            db.Add(segundaTarjeta);
            await db.SaveChangesAsync();
            await using var quinto = new AppDbContext(opciones, new EmpresaActual());
            await using var sexto = new AppDbContext(opciones, new EmpresaActual());
            var autorizar = new AutorizacionesRenovacionRepository(quinto).RegistrarAsync(cuenta.Id, segundaTarjeta.IdPublico, usuario.IdPublico, plan.Codigo, CicloFacturacion.Mensual.ToString(), precio, "PEN", "prueba", ahora, textoCondiciones, configuracionRenovacion.HuellaCondicionesRenovacion(), configuracionRenovacion.UrlCondicionesRenovacion);
            var deshabilitar = new TarjetasPagoRepository(sexto).DeshabilitarAsync(cuenta.Id, segundaTarjeta.IdPublico, ahora);
            await Task.WhenAll(autorizar, deshabilitar).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await autorizar) is not null ^ await deshabilitar, Is.True);
            var estadoFinal = await db.Set<TarjetaPago>().AsNoTracking().SingleAsync(x => x.IdPublico == segundaTarjeta.IdPublico);
            var vigente = await db.Set<AutorizacionRenovacion>().AsNoTracking().AnyAsync(x => x.TarjetaPagoId == segundaTarjeta.Id && x.RevocadaEl == null);
            Assert.That(vigente && estadoFinal.Estado != EstadoTarjetaPago.Activa, Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}