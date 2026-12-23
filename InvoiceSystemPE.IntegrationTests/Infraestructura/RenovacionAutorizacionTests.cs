using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Comprueba las condiciones y revocación de renovación sin efectuar cargos.</summary>
[TestFixture]
public sealed class RenovacionAutorizacionTests
{
    /// <summary>La renovación negociada conserva el precio y los beneficios después del pago confirmado.</summary>
    [Test]
    public async Task Reserva_personalizada_conserva_precio_y_beneficios_negociados()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var ahora = DateTime.UtcNow;
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var usuario = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Correo = "titular@example.invalid", Activo = true };
        var plan = new Plan { Id = 1, Codigo = "BASICO", Nombre = "Básico", PrecioMensual = 39, Activo = true, MaxEmpresas = 1 };
        var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = usuario.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 5, Usuarios = 3, ComprobantesMensuales = 1000 };
        var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 100, PrecioRenovacion = 140, Moneda = "PEN", Ciclo = CicloFacturacion.Mensual, MaxEmpresas = 5, MaxUsuarios = 3, MaxComprobantes = 1000, PermiteApi = true, AceptadoPor = usuario.IdPublico, AceptadoEl = ahora.AddDays(-1) };
        var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
        var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, PropuestaPersonalizada = propuesta, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Importe = 100, Moneda = "PEN", MaxEmpresas = 5, MaxUsuarios = 3, MaxComprobantesMes = 1000, PermiteApi = true, Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value };
        var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Activa, ClaveIdempotencia = Guid.NewGuid() };
        var protector = new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider());
        tarjeta.TarjetaProtegida = protector.Proteger(1, tarjeta.IdPublico, false, "crd_test_ficticia");
        db.AddRange(periodo, tarjeta, usuario, new Empresa { Id = 10, Cuenta = cuenta }, new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        await db.SaveChangesAsync();
        var configuracion = new OpcionesTarjetasPago { VersionCondicionesRenovacion = "v1", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de prueba" };
        var servicio = new RenovacionAutorizacionService(new EmpresasRepository(db), new SeguridadRepository(db), new AutorizacionesRenovacionRepository(db), configuracion, TimeProvider.System);
        var solicitudRenovacion = new SolicitudAutorizacionRenovacion(tarjeta.IdPublico, "BASICO", CicloFacturacion.Mensual, 140, "PEN", "v1", true, configuracion.HuellaCondicionesRenovacion());
        var autorizacion = await servicio.AutorizarAsync(10, usuario.IdPublico, solicitudRenovacion);
        Assert.That(autorizacion.Status, Is.True, autorizacion.Message);
        var repositorio = new ReservasRenovacionRepository(db, configuracion);
        var reserva = await repositorio.ReservarAsync(autorizacion.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30));
        Assert.That(reserva, Is.Not.Null);
        Assert.That(reserva.PrecioPeriodo, Is.EqualTo(140));
        propuesta.PrecioRenovacion = 141;
        await db.SaveChangesAsync();
        Assert.That((await repositorio.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow)).Intento, Is.Null);
        propuesta.PrecioRenovacion = 140;
        await db.SaveChangesAsync();
        var (Intento, Creado) = await repositorio.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Creado, Is.True);
            Assert.That(Intento.Orden.Importe, Is.EqualTo(140));
            Assert.That(Intento.Orden.MaxEmpresas, Is.EqualTo(5));
            Assert.That(Intento.Orden.PermiteApi, Is.True);
        }
        propuesta.PrecioRenovacion = 141;
        await db.SaveChangesAsync();
        Assert.That(await repositorio.TomarParaEnvioAsync(reserva.IdPublico, "v1", DateTime.UtcNow), Is.Null);
        propuesta.PrecioRenovacion = 140;
        await db.SaveChangesAsync();
        var ordenReservada = await db.Set<OrdenContratacion>().SingleAsync(x => x.Id == Intento.Orden.Id);
        ordenReservada.MaxEmpresas = 6;
        await db.SaveChangesAsync();
        Assert.That(await repositorio.TomarParaEnvioAsync(reserva.IdPublico, "v1", DateTime.UtcNow), Is.Null);
        ordenReservada.MaxEmpresas = 5;
        await db.SaveChangesAsync();
        var cargo = new CargoPasarela("chr_test_ficticio", 14000, 14000, "PEN", Intento.Orden.IdPublico, true, true, false, 0);
        var pasarela = new PasarelaCargoSimulada { Cargo = cargo };
        var procesador = new CargosTokenizadosService(null, null, null, new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), null, null, null, pasarela, null, TimeProvider.System);
        var emisor = new EnvioRenovacionService(repositorio, new IntentosPagoRepository(db), protector, pasarela, procesador, configuracion, TimeProvider.System);
        var resultado = await emisor.EnviarAsync(reserva.IdPublico);
        Assert.That(resultado.Status, Is.True, resultado.Message);
        var renovado = await db.Set<PeriodoContratado>().SingleAsync(x => x.Id != periodo.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True, resultado.Message);
            Assert.That(pasarela.Enviados, Is.EqualTo(1));
            Assert.That(renovado.PropuestaPersonalizadaId, Is.EqualTo(propuesta.Id));
            Assert.That(renovado.Importe, Is.EqualTo(140));
            Assert.That(renovado.MaxEmpresas, Is.EqualTo(5));
            Assert.That(renovado.PermiteApi, Is.True);
            Assert.That((await db.Set<AutorizacionRenovacion>().SingleAsync()).PeriodoContratadoId, Is.EqualTo(renovado.Id));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await emisor.EnviarAsync(reserva.IdPublico)).Status, Is.False);
            Assert.That(pasarela.Enviados, Is.EqualTo(1));
        }
    }

    /// <summary>Solo se guardan condiciones correctas y se conserva la revocación auditada.</summary>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task Autorizacion_exige_titular_tarjeta_periodo_y_precio_vigentes(bool fallaEnvio, bool revocarDuranteEnvio)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(10);
        await using var db = new AppDbContext(opciones, empresaActual);
        var ahora = DateTime.UtcNow;
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var usuario = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Correo = "titular@example.invalid", Activo = true };
        var plan = new Plan { Id = 1, Codigo = "BASICO", PrecioMensual = 39, Activo = true };
        var suscripcion = new Suscripcion { Id = 1, Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
        var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, CodigoPlan = "BASICO", Ciclo = CicloFacturacion.Mensual, Importe = 39, PrecioReferenciaCiclo = 39, Moneda = "PEN", Inicio = ahora.AddDays(-1), Fin = ahora.AddDays(29) };
        var tarjeta = new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Activa, ClaveIdempotencia = Guid.NewGuid() };
        var protector = new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider());
        tarjeta.TarjetaProtegida = protector.Proteger(1, tarjeta.IdPublico, false, "crd_test_ficticia");
        db.AddRange(cuenta, usuario, plan, suscripcion, periodo, tarjeta, new Empresa { Id = 10, Cuenta = cuenta }, new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        await db.SaveChangesAsync();
        var configuracion = new OpcionesTarjetasPago { VersionCondicionesRenovacion = "v1", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de prueba" };
        var servicio = new RenovacionAutorizacionService(new EmpresasRepository(db), new SeguridadRepository(db), new AutorizacionesRenovacionRepository(db), configuracion, TimeProvider.System);
        var solicitud = new SolicitudAutorizacionRenovacion(tarjeta.IdPublico, "BASICO", CicloFacturacion.Mensual, 39, "PEN", "v1", true, configuracion.HuellaCondicionesRenovacion());

        Assert.That((await servicio.CondicionesAsync(10, usuario.IdPublico)).Value.Version, Is.EqualTo("v1"));
        configuracion.UrlCondicionesRenovacion = "http://ejemplo.invalid/condiciones";
        Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
        configuracion.UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones";
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.AutorizarAsync(10, Guid.NewGuid(), solicitud)).Status, Is.False);
            Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud with { ImporteMaximo = 38 })).Status, Is.False);
            Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud with { AceptaCondiciones = false })).Status, Is.False);
        }
        configuracion.TextoCondicionesRenovacion = "Condiciones modificadas";
        Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
        configuracion.TextoCondicionesRenovacion = "Condiciones de prueba";
        periodo.PropuestaPersonalizadaId = 999;
        await db.SaveChangesAsync();
        Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
        periodo.PropuestaPersonalizadaId = null;
        await db.SaveChangesAsync();
        var autorizada = await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(autorizada.Status, Is.True);
            Assert.That(autorizada.Value.CobroAutomaticoDisponible, Is.False);
            Assert.That(autorizada.Value.TextoCondiciones, Is.EqualTo(configuracion.TextoCondicionesRenovacion));
            Assert.That(autorizada.Value.HuellaCondiciones, Is.EqualTo(configuracion.HuellaCondicionesRenovacion()));
            Assert.That(autorizada.Value.UrlCondiciones, Is.EqualTo(configuracion.UrlCondicionesRenovacion));
        }
        var evidencia = await db.Set<AutorizacionRenovacion>().SingleAsync();
        var textoOriginal = evidencia.TextoCondicionesUtf8;
        evidencia.TextoCondicionesUtf8 = System.Text.Encoding.UTF8.GetBytes("Texto alterado");
        await db.SaveChangesAsync();
        Assert.That((await servicio.ObtenerAsync(10, usuario.IdPublico)).Status, Is.False);
        evidencia.TextoCondicionesUtf8 = textoOriginal;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.ObtenerAsync(10, usuario.IdPublico)).Value.TextoCondiciones, Is.EqualTo("Condiciones de prueba"));
            Assert.That((await servicio.ObtenerAsync(10, Guid.NewGuid())).Status, Is.False);
        }
        var empresas = new EmpresasRepository(db);
        var seguridad = new SeguridadRepository(db);
        var suscripciones = new SuscripcionesRepository(db);
        var cupones = new CuponesRepository(db);
        var proyeccion = new RenovacionProyeccionService(empresas, seguridad, suscripciones, new AutorizacionesRenovacionRepository(db), new CotizacionCambioService(empresas, seguridad, suscripciones, TimeProvider.System, cupones), cupones, configuracion);
        var vigente = await proyeccion.ConsultarAsync(10, usuario.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(vigente.Status, Is.True);
            Assert.That(vigente.Value.ImporteReferencial, Is.EqualTo(39));
            Assert.That(vigente.Value.DentroDelLimite, Is.True);
            Assert.That(vigente.Value.CobroAutomaticoDisponible, Is.False);
        }
        plan.PrecioMensual = 45;
        await db.SaveChangesAsync();
        var subio = await proyeccion.ConsultarAsync(10, usuario.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(subio.Value.ImporteReferencial, Is.EqualTo(45));
            Assert.That(subio.Value.DentroDelLimite, Is.False);
        }
        var reservas = new ReservasRenovacionRepository(db, configuracion);
        periodo.PropuestaPersonalizadaId = 999;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await proyeccion.ConsultarAsync(10, usuario.IdPublico)).Status, Is.False);
            Assert.That(await reservas.ReservarAsync(autorizada.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        }
        periodo.PropuestaPersonalizadaId = null;
        await db.SaveChangesAsync();
        configuracion.TextoCondicionesRenovacion = "Condiciones modificadas";
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await proyeccion.ConsultarAsync(10, usuario.IdPublico)).Status, Is.False);
            Assert.That(await reservas.ReservarAsync(autorizada.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        }
        configuracion.TextoCondicionesRenovacion = "Condiciones de prueba";
        Assert.That(await reservas.ReservarAsync(autorizada.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        plan.PrecioMensual = 39;
        await db.SaveChangesAsync();
        Assert.That(await reservas.ReservarAsync(autorizada.Value.Id, "otra", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        var reserva = await reservas.ReservarAsync(autorizada.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reserva.Importe, Is.EqualTo(39));
            Assert.That((await reservas.ReservarAsync(autorizada.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30))).Id, Is.EqualTo(reserva.Id));
        }
        plan.PrecioMensual = 45;
        await db.SaveChangesAsync();
        Assert.That((await reservas.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow)).Intento, Is.Null);
        plan.PrecioMensual = 39;
        await db.SaveChangesAsync();
        configuracion.TextoCondicionesRenovacion = "Condiciones modificadas";
        Assert.That((await reservas.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow)).Intento, Is.Null);
        configuracion.TextoCondicionesRenovacion = "Condiciones de prueba";
        var (intento, creado) = await reservas.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow);
        var (repetidoIntento, repetidoCreado) = await reservas.PrepararIntentoAsync(reserva.IdPublico, "v1", DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(creado, Is.True);
            Assert.That(repetidoCreado, Is.False);
            Assert.That(repetidoIntento.Id, Is.EqualTo(intento.Id));
            Assert.That(intento.Medio, Is.EqualTo(MedioIntentoPago.CargoRecurrente));
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.EqualTo(1));
        }
        var registroAutorizacion = await db.Set<AutorizacionRenovacion>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(System.Text.Encoding.UTF8.GetString(registroAutorizacion.TextoCondicionesUtf8), Is.EqualTo(configuracion.TextoCondicionesRenovacion));
            Assert.That(registroAutorizacion.HuellaCondiciones, Is.EqualTo(configuracion.HuellaCondicionesRenovacion()));
        }
        configuracion.TextoCondicionesRenovacion = "Condiciones modificadas";
        Assert.That(await reservas.TomarParaEnvioAsync(reserva.IdPublico, "v1", DateTime.UtcNow), Is.Null);
        configuracion.TextoCondicionesRenovacion = "Condiciones de prueba";
        registroAutorizacion.RevocadaEl = DateTime.UtcNow;
        await db.SaveChangesAsync();
        Assert.That(await reservas.TomarParaEnvioAsync(reserva.IdPublico, "v1", DateTime.UtcNow), Is.Null);
        registroAutorizacion.RevocadaEl = null;
        await db.SaveChangesAsync();
        var cargo = new CargoPasarela("chr_test_ficticio", 3900, 3900, "PEN", intento.Orden.IdPublico, true, true, false, 0);
        var pasarela = new PasarelaCargoSimulada { Cargo = cargo, FallarEnvio = fallaEnvio };
        if (revocarDuranteEnvio)
        {
            pasarela.AntesDeResponder = async () =>
            {
                var revocacion = await servicio.RevocarAsync(10, usuario.IdPublico);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(revocacion.Status, Is.True);
                    Assert.That(revocacion.Value.CargoPendiente, Is.True);
                }
            };
        }
        var procesador = new CargosTokenizadosService(null, null, null, new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), null, null, null, pasarela, null, TimeProvider.System);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await procesador.ProcesarCargoConsultadoAsync(cargo with { Centimos = 3800 })).Status, Is.False);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        var emisor = new EnvioRenovacionService(reservas, new IntentosPagoRepository(db), protector, pasarela, procesador, configuracion, TimeProvider.System);
        var opcionesProceso = new OpcionesRenovacionAutomatica { Habilitado = false, AnticipacionHoras = 720, TamanoLote = 10 };
        var proceso = new ProcesadorRenovacionesService(reservas, emisor, pasarela, configuracion, opcionesProceso, TimeProvider.System);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await proceso.ProcesarLoteAsync(0)).Evaluadas, Is.Zero);
            Assert.That(pasarela.Enviados, Is.Zero);
        }
        opcionesProceso.Habilitado = true;
        var resultadoEnvio = await proceso.ProcesarLoteAsync(0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultadoEnvio.Evaluadas, Is.EqualTo(1));
            Assert.That(resultadoEnvio.Verificadas, Is.EqualTo(fallaEnvio ? 0 : 1));
            Assert.That(resultadoEnvio.Pendientes, Is.EqualTo(fallaEnvio ? 1 : 0));
            Assert.That(pasarela.Enviados, Is.EqualTo(1));
            Assert.That((await proceso.ProcesarLoteAsync(0)).Evaluadas, Is.Zero);
        }
        Assert.That(pasarela.Enviados, Is.EqualTo(1));
        if (fallaEnvio)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<IntentoPago>().SingleAsync()).Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            }
        }
        else
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await procesador.ProcesarCargoConsultadoAsync(cargo)).Status, Is.True);
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
            }
            var periodoRenovado = await db.Set<PeriodoContratado>().SingleAsync(x => x.Id != periodo.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<AutorizacionRenovacion>().AsNoTracking().SingleAsync()).PeriodoContratadoId, Is.EqualTo(revocarDuranteEnvio ? periodo.Id : periodoRenovado.Id));
                Assert.That(reserva.PeriodoOrigenId, Is.EqualTo(periodo.Id));
            }
        }

        if (revocarDuranteEnvio)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await servicio.ObtenerAsync(10, usuario.IdPublico)).Value, Is.Null);
                Assert.That((await db.Set<AutorizacionRenovacion>().AsNoTracking().SingleAsync()).RevocadaEl, Is.Not.Null);
            }
            return;
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.AutorizarAsync(10, usuario.IdPublico, solicitud)).Status, Is.False);
            Assert.That((await servicio.ObtenerAsync(10, usuario.IdPublico)).Value.Id, Is.EqualTo(autorizada.Value.Id));
        }
        var repositorioTarjetas = new TarjetasPagoRepository(db);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repositorioTarjetas.DeshabilitarAsync(cuenta.Id, tarjeta.IdPublico, ahora), Is.False);
            var revocada = await servicio.RevocarAsync(10, usuario.IdPublico);
            Assert.That(revocada.Status, Is.True);
            Assert.That(revocada.Value.CargoPendiente, Is.EqualTo(fallaEnvio));
            Assert.That(await reservas.ReservarAsync(autorizada.Value.Id, "v1", ahora, TimeSpan.FromDays(30)), Is.Null);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repositorioTarjetas.DeshabilitarAsync(cuenta.Id, tarjeta.IdPublico, ahora), Is.True);
            Assert.That((await servicio.ObtenerAsync(10, usuario.IdPublico)).Value, Is.Null);
            Assert.That((await db.Set<AutorizacionRenovacion>().SingleAsync()).RevocadaPor, Is.EqualTo(usuario.IdPublico));
            Assert.That(db.Auditorias.Select(x => x.Accion), Does.Contain("suscripcion.renovacion.autorizar").And.Contain("suscripcion.renovacion.revocar"));
        }
    }

    private sealed class PasarelaCargoSimulada : IPasarelaCargos, IPasarelaCargosRecurrentes
    {
        public CargoPasarela Cargo { get; set; }
        public int Enviados { get; private set; }
        public bool FallarEnvio { get; set; }
        public Func<Task> AntesDeResponder { get; set; }

        public bool Disponible()
        {
            return true;
        }

#pragma warning disable S4136
        public Task<CargoPasarela> CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S4136
        {
            throw new NotSupportedException();
        }

        public Task<CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Cargo);
        }

        public async Task<CargoPasarela> CrearAsync(SolicitudCargoRecurrentePasarela solicitud, CancellationToken cancellationToken = default)
        {
            Assert.That(solicitud.Tarjeta, Is.EqualTo("crd_test_ficticia"));
            Enviados++;
            if (AntesDeResponder is not null)
            {
                await AntesDeResponder();
            }

            if (FallarEnvio)
            {
                throw new HttpRequestException();
            }

            return Cargo;
        }
    }
}