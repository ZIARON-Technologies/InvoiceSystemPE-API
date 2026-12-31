using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica aislamiento, idempotencia y auditoría de solicitudes comerciales.</summary>
[TestFixture]
public sealed class SolicitudesPlanPersonalizadoTests
{
    private static readonly Guid DestinoPrueba = Guid.NewGuid();
    private static readonly int[] VersionesEsperadas = [2, 1];

    /// <summary>El cierre y la aceptación concurrentes producen un único estado coherente.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Cierre_y_aceptacion_no_se_superponen_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Ana", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash", Activo = true };
            var operador = new Usuario { Correo = "operador@example.invalid", Nombres = "Luis", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash", Activo = true, MfaHabilitado = true };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, ClaveIdempotencia = Guid.NewGuid(), SolicitadoPor = titular.IdPublico, Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100 };
            var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 100, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Condiciones de prueba", VenceEl = ahora.AddDays(1), CreadoEl = ahora, CreadoPor = operador.IdPublico, Version = 1 };
            db.AddRange(propuesta, operador, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new PermisoPlataformaUsuario { Usuario = operador, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar });
            await db.SaveChangesAsync();
            await db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, false));
            Assert.That(await new SolicitudesPlanPersonalizadoRepository(db).CerrarAsync(solicitud.IdPublico, operador.IdPublico, "Solicitud atendida", ahora), Is.False);
            var sinPermiso = new PropuestaPlanPersonalizado { PlanBaseId = plan.Id, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 120, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Prueba", VenceEl = ahora.AddDays(1), CreadoEl = ahora, CreadoPor = operador.IdPublico };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new SolicitudesPlanPersonalizadoRepository(db).ProponerAsync(solicitud.IdPublico, sinPermiso), Is.Null);
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.plan-personalizado.cerrar"), Is.Zero);
            }
            await db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, true));
            await using var contextoA = new AppDbContext(opciones, new EmpresaActual());
            await using var contextoB = new AppDbContext(opciones, new EmpresaActual());
            var cerrar = new SolicitudesPlanPersonalizadoRepository(contextoA).CerrarAsync(solicitud.IdPublico, operador.IdPublico, "Solicitud atendida", ahora);
            var aceptar = new SolicitudesPlanPersonalizadoRepository(contextoB).AceptarPropuestaAsync(cuenta.Id, propuesta.IdPublico, titular.IdPublico, ahora);
            await Task.WhenAll((Task)cerrar, aceptar).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await cerrar) ^ ((await aceptar) is not null), Is.True);
            var estado = await db.Set<SolicitudPlanPersonalizado>().AsNoTracking().Include(x => x.Propuestas).SingleAsync(x => x.Id == solicitud.Id);
            Assert.That(estado.CerradaEl is not null && estado.Propuestas.Any(x => x.AceptadoEl is not null), Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>El cierre administrativo conserva el motivo y no afecta propuestas aceptadas.</summary>
    [Test]
    public async Task Plataforma_cierra_solo_solicitudes_sin_aceptacion()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var operador = new Usuario { Id = 2, Activo = true, MfaHabilitado = true };
        var titular = new Usuario { Id = 3, Activo = true };
        var pendiente = new SolicitudPlanPersonalizado { Cuenta = cuenta, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 1, ComprobantesMensuales = 100 };
        var aceptada = new SolicitudPlanPersonalizado { Cuenta = cuenta, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 1, ComprobantesMensuales = 100 };
        var propuesta = new PropuestaPlanPersonalizado { Solicitud = aceptada, AceptadoEl = DateTime.UtcNow, AceptadoPor = Guid.NewGuid() };
        var propuestaPendiente = new PropuestaPlanPersonalizado { Solicitud = pendiente, VenceEl = DateTime.UtcNow.AddDays(1) };
        db.AddRange(cuenta, operador, titular, propuestaPendiente, propuesta, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new PermisoPlataformaUsuario { Usuario = operador, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var repo = new SolicitudesPlanPersonalizadoRepository(db);
        var plataforma = new SolicitudesPlanPersonalizadoPlataformaService(repo, new UsuariosRepository(db), new RegistroAuditoriaRepository(db, new ClientePrueba(), TimeProvider.System), TimeProvider.System);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await plataforma.CerrarAsync(operador.IdPublico, pendiente.IdPublico, " ")).Status, Is.False);
            Assert.That((await plataforma.CerrarAsync(operador.IdPublico, aceptada.IdPublico, "Atendida")).Status, Is.False);
            Assert.That((await plataforma.CerrarAsync(operador.IdPublico, pendiente.IdPublico, "  Solicitud duplicada  ")).Status, Is.True);
            Assert.That((await plataforma.CerrarAsync(operador.IdPublico, pendiente.IdPublico, "Otro motivo")).Status, Is.False);
            Assert.That(pendiente.MotivoCierre, Is.EqualTo("Solicitud duplicada"));
            Assert.That(pendiente.CerradaPor, Is.EqualTo(operador.IdPublico));
            Assert.That((await plataforma.ListarAsync(operador.IdPublico, 0, 20)).Value.Single(x => x.Solicitud.Id == pendiente.IdPublico).Estado, Is.EqualTo("cerrada"));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.plan-personalizado.cerrar"), Is.EqualTo(1));
            Assert.That(await repo.AceptarPropuestaAsync(cuenta.Id, propuestaPendiente.IdPublico, titular.IdPublico, DateTime.UtcNow), Is.Null);
        }
    }
    /// <summary>Solo el titular registra y consulta sus solicitudes; el reintento no crea cobros.</summary>
    [TestCase(0, false)]
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(0, true)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public async Task Solicitud_es_idempotente_y_aislada_por_cuenta(int medio, bool cambioInmediato)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var titular = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Activo = true, Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba" };
        var otro = new Usuario { Id = 2, IdPublico = Guid.NewGuid(), Activo = true };
        db.AddRange(new PermisoPlataformaUsuario { Usuario = titular, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar }, new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", PrecioMensual = 39, PrecioAnual = 390, Activo = true }, titular, otro, new Cuenta { Id = 1, Activo = true }, new Cuenta { Id = 2, Activo = true }, new Empresa { Id = 10, CuentaId = 1 }, new Empresa { Id = 20, CuentaId = 2 }, new CuentaUsuario { CuentaId = 1, UsuarioId = 1, EsPropietario = true }, new CuentaUsuario { CuentaId = 2, UsuarioId = 2, EsPropietario = true });
        await db.SaveChangesAsync();
        db.Set<DestinoTransferencia>().Add(new DestinoTransferencia { IdPublico = DestinoPrueba, EntidadFinanciera = new EntidadFinanciera { Codigo = "BANCO", Nombre = "Banco" }, Entidad = "Banco de prueba", Titular = "Titular de prueba", Moneda = "PEN", NumeroCuenta = "123456789" });
        await db.SaveChangesAsync();
        var servicio = new SolicitudesPlanPersonalizadoService(new EmpresasRepository(db), new SeguridadRepository(db), new SolicitudesPlanPersonalizadoRepository(db), TimeProvider.System);
        var entrada = new SolicitudPlanPersonalizadoEntrada(Guid.NewGuid(), 100, 8, 5000, true, "Estudio contable");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.RegistrarAsync(10, otro.IdPublico, entrada)).Status, Is.False);
            Assert.That((await servicio.RegistrarAsync(10, titular.IdPublico, entrada with { Empresas = 0 })).Status, Is.False);
        }
        var primera = await servicio.RegistrarAsync(10, titular.IdPublico, entrada);
        var repetida = await servicio.RegistrarAsync(10, titular.IdPublico, entrada);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status && repetida.Status, Is.True);
            Assert.That(repetida.Value.Id, Is.EqualTo(primera.Value.Id));
            Assert.That((await servicio.RegistrarAsync(10, titular.IdPublico, entrada with { Empresas = 101 })).Status, Is.False);
            Assert.That((await servicio.ListarAsync(20, otro.IdPublico, 0, 20)).Value, Is.Empty);
            Assert.That((await servicio.ListarAsync(10, titular.IdPublico, 0, 20)).Value, Has.Count.EqualTo(1));
            Assert.That(await db.Set<SolicitudPlanPersonalizado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.plan-personalizado.solicitar"), Is.EqualTo(1));
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }

        var plataforma = new SolicitudesPlanPersonalizadoPlataformaService(new SolicitudesPlanPersonalizadoRepository(db), new UsuariosRepository(db), new RegistroAuditoriaRepository(db, new ClientePrueba(), TimeProvider.System), TimeProvider.System);
        Assert.That((await plataforma.ListarAsync(titular.IdPublico, 0, 20)).Status, Is.False);
        titular.MfaHabilitado = true;
        await db.SaveChangesAsync();
        var listado = await plataforma.ListarAsync(titular.IdPublico, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Status, Is.True);
            Assert.That(listado.Value.Single().Solicitud.Id, Is.EqualTo(primera.Value.Id));
            Assert.That(listado.Value.Single().Estado, Is.EqualTo("pendiente"));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.planes-personalizados.listar"), Is.EqualTo(1));
        }

        var propuestas = new PropuestasPersonalizadasService(new SolicitudesPlanPersonalizadoRepository(db), new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new SuscripcionesRepository(db), new AplicacionPagosRepository(db), new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var entradaPropuesta = new PropuestaPersonalizadaEntrada(120m, "PEN", InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, 100, 8, 5000, true, "Condiciones acordadas", DateTime.UtcNow.AddDays(7), "BASICO", 140m);
        Assert.That((await propuestas.ProponerAsync(otro.IdPublico, primera.Value.Id, entradaPropuesta)).Status, Is.False);
        var publicada = await propuestas.ProponerAsync(titular.IdPublico, primera.Value.Id, entradaPropuesta);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(publicada.Status, Is.True);
            Assert.That(publicada.Value.PrecioRenovacion, Is.EqualTo(140m));
            Assert.That((await propuestas.ProponerAsync(titular.IdPublico, primera.Value.Id, entradaPropuesta with { PrecioRenovacion = -1 })).Status, Is.False);
        }
        var repetidaPropuesta = await propuestas.ProponerAsync(titular.IdPublico, primera.Value.Id, entradaPropuesta);
        Assert.That(repetidaPropuesta.Value.Id, Is.EqualTo(publicada.Value.Id));
        var revisada = await propuestas.ProponerAsync(titular.IdPublico, primera.Value.Id, entradaPropuesta with { Precio = 130m });
        Assert.That(revisada.Value.Version, Is.EqualTo(2));
        var bandejaPropuesta = await plataforma.ListarAsync(titular.IdPublico, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(bandejaPropuesta.Value.Single().Estado, Is.EqualTo("propuesta"));
            Assert.That(bandejaPropuesta.Value.Single().PropuestaVigente.Version, Is.EqualTo(2));
        }
        var historial = await propuestas.HistorialAsync(10, titular.IdPublico, primera.Value.Id, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(historial.Value.Select(x => x.Version), Is.EqualTo(VersionesEsperadas));
            Assert.That(historial.Value[1].ReemplazadaEl, Is.Not.Null);
            Assert.That((await propuestas.HistorialAsync(10, titular.IdPublico, primera.Value.Id, 2, 20)).Value.Single().Version, Is.EqualTo(1));
            Assert.That((await propuestas.HistorialAsync(20, otro.IdPublico, primera.Value.Id, 0, 20)).Value, Is.Empty);
            Assert.That((await propuestas.HistorialAsync(10, otro.IdPublico, primera.Value.Id, 0, 20)).Status, Is.False);
            Assert.That((await propuestas.AceptarAsync(10, titular.IdPublico, publicada.Value.Id, true)).Status, Is.False);
        }
        publicada = revisada;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await propuestas.ObtenerAsync(20, otro.IdPublico, primera.Value.Id)).Status, Is.False);
            Assert.That((await propuestas.ObtenerAsync(10, titular.IdPublico, primera.Value.Id)).Value.Precio, Is.EqualTo(130m));
            Assert.That((await propuestas.AceptarAsync(10, titular.IdPublico, publicada.Value.Id, false)).Status, Is.False);
            Assert.That((await propuestas.AceptarAsync(20, otro.IdPublico, publicada.Value.Id, true)).Status, Is.False);
        }
        var aceptada = await propuestas.AceptarAsync(10, titular.IdPublico, publicada.Value.Id, true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(aceptada.Status, Is.True);
            Assert.That(aceptada.Value.AceptadoEl, Is.Not.Null);
            Assert.That((await servicio.RetirarAsync(10, titular.IdPublico, primera.Value.Id)).Status, Is.False);
            Assert.That((await plataforma.ListarAsync(titular.IdPublico, 0, 20)).Value.Single().Estado, Is.EqualTo("aceptada"));
            Assert.That((await propuestas.ProponerAsync(titular.IdPublico, primera.Value.Id, entradaPropuesta with { Precio = 140m })).Status, Is.False);
            Assert.That((await propuestas.AceptarAsync(10, titular.IdPublico, publicada.Value.Id, true)).Status, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.plan-personalizado.aceptar"), Is.EqualTo(1));
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
        }
        db.Suscripciones.Add(new Suscripcion { CuentaId = 1, PlanId = 2, Estado = InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow.AddDays(-1) });
        await db.SaveChangesAsync();
        var claveOrden = Guid.NewGuid();
        var orden = await propuestas.CrearOrdenAsync(10, titular.IdPublico, publicada.Value.Id, claveOrden);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(orden.Status, Is.True);
            Assert.That(orden.Value.Importe, Is.EqualTo(130m));
            Assert.That(orden.Value.MaxEmpresas, Is.EqualTo(100));
            Assert.That((await propuestas.CrearOrdenAsync(10, titular.IdPublico, publicada.Value.Id, claveOrden)).Value.IdPublico, Is.EqualTo(orden.Value.IdPublico));
            Assert.That((await propuestas.CrearOrdenAsync(20, otro.IdPublico, publicada.Value.Id, Guid.NewGuid())).Status, Is.False);
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        var ordenPersistida = await db.Set<OrdenContratacion>().SingleAsync();
        ordenPersistida.Importe = 1;
        await db.SaveChangesAsync();
        var intento = new IntentoPago { OrdenContratacionId = ordenPersistida.Id, AceptadoPor = titular.IdPublico, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddMinutes(10) };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await new IntentosPagoRepository(db).ReservarAsync(1, intento), Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.ExisteOtraOrdenPendiente));
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
        }
        ordenPersistida.Importe = 130;
        await db.SaveChangesAsync();
        var condiciones = new CondicionesCheckout(orden.Value.CodigoPlan, orden.Value.Ciclo, orden.Value.Importe, orden.Value.MaxEmpresas, orden.Value.MaxUsuarios, orden.Value.MaxComprobantesMes, orden.Value.PermiteApi);
        if (medio == 1)
        {
            var cargos = new CargosTokenizadosService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), null, null, new PasarelaCargoPrueba(), new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            var resultado = await cargos.CrearAsync(10, titular.IdPublico, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = condiciones });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultado.Status, Is.True, resultado.Message);
                Assert.That(resultado.Value.Pago, Is.Not.Null);
            }
            Assert.That(resultado.Value.Pago.PendienteAplicacion, Is.False);
        }
        else if (medio == 2)
        {
            var almacenamiento = new AlmacenPrueba();
            var repoVoucher = new VouchersTransferenciaRepository(db, almacenamiento);
            var vouchers = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repoVoucher, new CuponesRepository(db), null, null, new AnalizadorPrueba(), new InvoiceSystemPE.Domain.Interfaces.OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            var contenido = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            var recibido = await vouchers.RegistrarAsync(10, titular.IdPublico, orden.Value.IdPublico, DestinoPrueba, true, condiciones, contenido);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(recibido.Status, Is.True, recibido.Message);
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            }
            otro.MfaHabilitado = true;
            db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = otro.Id, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosResolver });
            await db.SaveChangesAsync();
            var entidad = await db.Set<EntidadFinanciera>().SingleAsync(x => x.Codigo == "BANCO");
            var voucherGuardado = await db.Set<VoucherTransferencia>().Include(x => x.DestinoTransferencia).SingleAsync(x => x.IdPublico == recibido.Value.IdPublico);
            Assert.That(voucherGuardado.DestinoTransferencia?.EntidadFinancieraId, Is.EqualTo(entidad.Id), "La entidad debe coincidir con el destino registrado.");
            var resuelto = await repoVoucher.ResolverAsync(recibido.Value.IdPublico, otro.IdPublico, true, "Pago confirmado", entidad.Id, new string('A', 64), 130m, DateTime.UtcNow);
            Assert.That(resuelto, Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoResolucionVoucher.Resuelto));
        }
        else
        {
            var checkout = new CheckoutService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), null, null, new PasarelaPrueba(), new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            var preparado = await checkout.PrepararAsync(10, titular.IdPublico, orden.Value.IdPublico, new SolicitudCheckout("51999999999", true, condiciones));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(preparado.Status, Is.True, preparado.Message);
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            }
            var verificado = await checkout.VerificarPagoAsync(10, titular.IdPublico, orden.Value.IdPublico);
            Assert.That(verificado.Status, Is.True, verificado.Message);
        }
        var periodo = await db.Set<PeriodoContratado>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(periodo.MaxEmpresas, Is.EqualTo(100));
            Assert.That(periodo.PropuestaPersonalizadaId, Is.Not.Null);
            Assert.That(periodo.MaxUsuarios, Is.EqualTo(8));
            Assert.That(periodo.MaxComprobantesMes, Is.EqualTo(5000));
            Assert.That(periodo.PermiteApi, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(medio == 2 ? 0 : 1));
        }

        var tarjetaRenovacion = new TarjetaPago { CuentaId = 1, ClaveIdempotencia = Guid.NewGuid(), Estado = EstadoTarjetaPago.Activa, TarjetaProtegida = "cifrado", VersionCondiciones = "v1" };
        db.Add(tarjetaRenovacion);
        await db.SaveChangesAsync();
        var condicionesRenovacion = new InvoiceSystemPE.Domain.Interfaces.OpcionesTarjetasPago { VersionCondicionesRenovacion = "v1", UrlCondicionesRenovacion = "https://ejemplo.invalid/condiciones", TextoCondicionesRenovacion = "Condiciones de renovación" };
        var autorizaciones = new RenovacionAutorizacionService(new EmpresasRepository(db), new SeguridadRepository(db), new AutorizacionesRenovacionRepository(db), condicionesRenovacion, TimeProvider.System);
        var solicitudRenovacion = new SolicitudAutorizacionRenovacion(tarjetaRenovacion.IdPublico, "BASICO", InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, 140, "PEN", "v1", true, condicionesRenovacion.HuellaCondicionesRenovacion());
        var propuestaRenovacionPersistida = await db.Set<PropuestaPlanPersonalizado>().SingleAsync(x => x.Id == periodo.PropuestaPersonalizadaId);
        propuestaRenovacionPersistida.PrecioRenovacion = null;
        await db.SaveChangesAsync();
        Assert.That((await autorizaciones.AutorizarAsync(10, titular.IdPublico, solicitudRenovacion)).Status, Is.False);
        propuestaRenovacionPersistida.PrecioRenovacion = 140;
        await db.SaveChangesAsync();
        Assert.That((await autorizaciones.AutorizarAsync(10, titular.IdPublico, solicitudRenovacion with { ImporteMaximo = 39 })).Status, Is.False);
        var autorizadaRenovacion = await autorizaciones.AutorizarAsync(10, titular.IdPublico, solicitudRenovacion);
        Assert.That(autorizadaRenovacion.Status, Is.True, autorizadaRenovacion.Message);
        var repositorioEmpresasRenovacion = new EmpresasRepository(db);
        var repositorioSeguridadRenovacion = new SeguridadRepository(db);
        var repositorioSuscripcionesRenovacion = new SuscripcionesRepository(db);
        var cuponesRenovacion = new CuponesRepository(db);
        var proyeccionRenovacion = new RenovacionProyeccionService(repositorioEmpresasRenovacion, repositorioSeguridadRenovacion, repositorioSuscripcionesRenovacion, new AutorizacionesRenovacionRepository(db), new CotizacionCambioService(repositorioEmpresasRenovacion, repositorioSeguridadRenovacion, repositorioSuscripcionesRenovacion, TimeProvider.System, cuponesRenovacion), cuponesRenovacion, condicionesRenovacion);
        var renovacionPersonalizada = await proyeccionRenovacion.ConsultarAsync(10, titular.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacionPersonalizada.Status, Is.True, renovacionPersonalizada.Message);
            Assert.That(renovacionPersonalizada.Value.PrecioPeriodo, Is.EqualTo(140m));
            Assert.That(renovacionPersonalizada.Value.CobroAutomaticoDisponible, Is.False);
            Assert.That((await autorizaciones.RevocarAsync(10, titular.IdPublico)).Status, Is.True);
        }

        var solicitudCambio = await servicio.RegistrarAsync(10, titular.IdPublico, entrada with { ClaveIdempotencia = Guid.NewGuid() });
        var ofertaCambio = await propuestas.ProponerAsync(titular.IdPublico, solicitudCambio.Value.Id, entradaPropuesta with { Precio = 150m });
        Assert.That((await propuestas.AceptarAsync(10, titular.IdPublico, ofertaCambio.Value.Id, true)).Status, Is.True);

        var cotizadorPersonalizado = new CotizacionPropuestaInmediataService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new SolicitudesPlanPersonalizadoRepository(db), TimeProvider.System);
        var simulacion = await cotizadorPersonalizado.ConsultarAsync(10, titular.IdPublico, solicitudCambio.Value.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(simulacion.Status, Is.True, simulacion.Message);
            Assert.That(simulacion.Value.PropuestaId, Is.EqualTo(ofertaCambio.Value.Id));
            Assert.That(simulacion.Value.ImporteReferencial, Is.EqualTo(simulacion.Value.CostoProporcional - simulacion.Value.CreditoNoConsumido));
            Assert.That((await cotizadorPersonalizado.ConsultarAsync(20, otro.IdPublico, solicitudCambio.Value.Id)).Status, Is.False);
        }
        var ofertaPersistida = await db.Set<PropuestaPlanPersonalizado>().SingleAsync(x => x.IdPublico == ofertaCambio.Value.Id);
        ofertaPersistida.MaxEmpresas = 1;
        await db.SaveChangesAsync();
        Assert.That((await cotizadorPersonalizado.ConsultarAsync(10, titular.IdPublico, solicitudCambio.Value.Id)).Status, Is.False);
        ofertaPersistida.MaxEmpresas = 100;
        await db.SaveChangesAsync();
        var claveCambio = Guid.NewGuid();
        InvoiceSystemPE.Application.Comun.ApiResponse<OrdenContratacionDetalle> ordenCambio;
        if (cambioInmediato)
        {
            var vencidaCotizacion = new OrdenInmediataPersonalizadaEntrada(Guid.NewGuid(), true, simulacion.Value with { ConsultadoEl = simulacion.Value.ConsultadoEl.AddHours(-2) });
            Assert.That((await propuestas.CrearOrdenInmediataAsync(10, titular.IdPublico, vencidaCotizacion)).Status, Is.False);
            var alterada = new OrdenInmediataPersonalizadaEntrada(claveCambio, true, simulacion.Value with { ImporteReferencial = simulacion.Value.ImporteReferencial + 1 });
            Assert.That((await propuestas.CrearOrdenInmediataAsync(10, titular.IdPublico, alterada)).Status, Is.False);
            var solicitudOrden = new OrdenInmediataPersonalizadaEntrada(claveCambio, true, simulacion.Value);
            ordenCambio = await propuestas.CrearOrdenInmediataAsync(10, titular.IdPublico, solicitudOrden);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ordenCambio.Status, Is.True, ordenCambio.Message);
                Assert.That((await propuestas.CrearOrdenInmediataAsync(10, titular.IdPublico, solicitudOrden)).Value.IdPublico, Is.EqualTo(ordenCambio.Value.IdPublico));
                Assert.That(ordenCambio.Value.CambioAlFinalizar, Is.False);
                Assert.That(ordenCambio.Value.InicioPropuesto, Is.EqualTo(simulacion.Value.ConsultadoEl));
            }
        }
        else
        {
            ordenCambio = await propuestas.CrearOrdenAsync(10, titular.IdPublico, ofertaCambio.Value.Id, claveCambio);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ordenCambio.Status, Is.True, ordenCambio.Message);
                Assert.That(ordenCambio.Value.CambioAlFinalizar, Is.True);
                Assert.That(ordenCambio.Value.InicioPropuesto, Is.EqualTo(periodo.Fin));
            }
        }
        var repositorioEmpresas = new EmpresasRepository(db);
        var repositorioSeguridad = new SeguridadRepository(db);
        var repositorioSuscripciones = new SuscripcionesRepository(db);
        var opcionesPago = new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 };
        var gestorOrdenes = new OrdenesContratacionService(repositorioEmpresas, repositorioSeguridad, repositorioSuscripciones, new OrdenesContratacionRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), null, null, opcionesPago, TimeProvider.System);
        var terminosCambio = new CondicionesCheckout(ordenCambio.Value.CodigoPlan, ordenCambio.Value.Ciclo, ordenCambio.Value.Importe, ordenCambio.Value.MaxEmpresas, ordenCambio.Value.MaxUsuarios, ordenCambio.Value.MaxComprobantesMes, ordenCambio.Value.PermiteApi);
        if (medio == 1)
        {
            var cargosCambio = new CargosTokenizadosService(repositorioEmpresas, repositorioSeguridad, new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), null, gestorOrdenes, new PasarelaCargoPrueba(), opcionesPago, TimeProvider.System);
            var cargoCambio = await cargosCambio.CrearAsync(10, titular.IdPublico, ordenCambio.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = terminosCambio });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cargoCambio.Status, Is.True, cargoCambio.Message);
                Assert.That(cargoCambio.Value.Pago.PendienteAplicacion, Is.False);
            }
        }
        else if (medio == 2)
        {
            var repositorioVoucher = new VouchersTransferenciaRepository(db, new AlmacenPrueba());
            var vouchersCambio = new VouchersTransferenciaService(repositorioEmpresas, repositorioSeguridad, new IntentosPagoRepository(db), repositorioVoucher, new CuponesRepository(db), null, gestorOrdenes, new AnalizadorPrueba(), new InvoiceSystemPE.Domain.Interfaces.OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, opcionesPago, TimeProvider.System);
            var recibidoCambio = await vouchersCambio.RegistrarAsync(10, titular.IdPublico, ordenCambio.Value.IdPublico, DestinoPrueba, true, terminosCambio, [137, 80, 78, 71, 13, 10, 26, 10]);
            Assert.That(recibidoCambio.Status, Is.True, recibidoCambio.Message);
            var resueltoCambio = await repositorioVoucher.ResolverAsync(recibidoCambio.Value.IdPublico, otro.IdPublico, true, "Pago confirmado", 1, new string('B', 64), ordenCambio.Value.Importe, DateTime.UtcNow);
            Assert.That(resueltoCambio, Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoResolucionVoucher.Resuelto));
        }
        else
        {
            var checkoutCambio = new CheckoutService(repositorioEmpresas, repositorioSeguridad, new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), null, gestorOrdenes, new PasarelaPrueba(), opcionesPago, TimeProvider.System);
            var preparadoCambio = await checkoutCambio.PrepararAsync(10, titular.IdPublico, ordenCambio.Value.IdPublico, new SolicitudCheckout("51999999999", true, terminosCambio));
            Assert.That(preparadoCambio.Status, Is.True, preparadoCambio.Message);
            var pagoCambio = await checkoutCambio.VerificarPagoAsync(10, titular.IdPublico, ordenCambio.Value.IdPublico);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pagoCambio.Status, Is.True, pagoCambio.Message);
                Assert.That(pagoCambio.Value.PendienteAplicacion, Is.False);
            }
        }
        var siguiente = await db.Set<PeriodoContratado>().SingleAsync(x => x.Id != periodo.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(siguiente.Inicio, Is.EqualTo(cambioInmediato ? simulacion.Value.ConsultadoEl : periodo.Fin));
            Assert.That(siguiente.Importe, Is.EqualTo(cambioInmediato ? simulacion.Value.ImporteReferencial : 150m));
            Assert.That(siguiente.MaxEmpresas, Is.EqualTo(100));
        }

        var otraSolicitud = await servicio.RegistrarAsync(10, titular.IdPublico, entrada with { ClaveIdempotencia = Guid.NewGuid() });
        var otraPropuesta = await propuestas.ProponerAsync(titular.IdPublico, otraSolicitud.Value.Id, entradaPropuesta);
        var vencida = await db.Set<PropuestaPlanPersonalizado>().SingleAsync(x => x.IdPublico == otraPropuesta.Value.Id);
        vencida.VenceEl = DateTime.UtcNow.AddSeconds(-1);
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await propuestas.AceptarAsync(10, titular.IdPublico, vencida.IdPublico, true)).Status, Is.False);
            Assert.That(vencida.AceptadoEl, Is.Null);
        }
        var vencidas = await plataforma.ListarAsync(titular.IdPublico, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(vencidas.Value.Single(x => x.Solicitud.Id == otraSolicitud.Value.Id).Estado, Is.EqualTo("vencida"));
            Assert.That((await servicio.RetirarAsync(20, otro.IdPublico, otraSolicitud.Value.Id)).Status, Is.False);
            Assert.That((await servicio.RetirarAsync(10, titular.IdPublico, otraSolicitud.Value.Id)).Status, Is.True);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.RetirarAsync(10, titular.IdPublico, otraSolicitud.Value.Id)).Status, Is.True);
            Assert.That((await propuestas.ProponerAsync(titular.IdPublico, otraSolicitud.Value.Id, entradaPropuesta)).Status, Is.False);
            Assert.That((await plataforma.ListarAsync(titular.IdPublico, 0, 20)).Value.Single(x => x.Solicitud.Id == otraSolicitud.Value.Id).Estado, Is.EqualTo("retirada"));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.plan-personalizado.retirar"), Is.EqualTo(1));
        }
    }

    /// <summary>Una propuesta gratuita se aplica una sola vez sin crear un pago y puede evolucionar a un plan pagado.</summary>
    [Test]
    public async Task Propuesta_gratuita_crea_periodo_sin_pago_y_permanece_idempotente()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var titular = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Activo = true, MfaHabilitado = true };
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var plan = new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", PrecioMensual = 39, PrecioAnual = 390, Activo = true };
        var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = titular.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100 };
        var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 0, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, MaxEmpresas = 2, MaxUsuarios = 2, MaxComprobantes = 100, Condiciones = "Mes de cortesía", Version = 1, VenceEl = DateTime.UtcNow.AddDays(1), AceptadoEl = DateTime.UtcNow.AddMinutes(-1), AceptadoPor = titular.IdPublico };
        db.AddRange(propuesta, titular, new PermisoPlataformaUsuario { Usuario = titular, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar }, new Empresa { Id = 10, Cuenta = cuenta }, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow.AddDays(-1) });
        await db.SaveChangesAsync();
        var servicio = new PropuestasPersonalizadasService(new SolicitudesPlanPersonalizadoRepository(db), new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new SuscripcionesRepository(db), new AplicacionPagosRepository(db), new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var orden = await servicio.CrearOrdenAsync(10, titular.IdPublico, propuesta.IdPublico, Guid.NewGuid());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(orden.Status, Is.True, orden.Message);
            Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, orden.Value.IdPublico, false)).Status, Is.False);
            Assert.That((await servicio.AplicarGratuitaAsync(10, Guid.NewGuid(), orden.Value.IdPublico, true)).Status, Is.False);
            Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, orden.Value.IdPublico, true)).Status, Is.True);
        }
        Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, orden.Value.IdPublico, true)).Status, Is.True);
        var periodo = await db.Set<PeriodoContratado>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(periodo.Importe, Is.Zero);
            Assert.That(periodo.MaxEmpresas, Is.EqualTo(2));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.plan-personalizado.aplicar-gratis"), Is.EqualTo(1));
        }
        var cotizacion = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
        plan.PrecioMensual = 59;
        db.Planes.Add(new Plan { Id = 3, Codigo = "PRO", Nombre = "Pro", PrecioMensual = 79, Activo = true });
        await db.SaveChangesAsync();
        var mejora = await cotizacion.ConsultarAsync(10, titular.IdPublico, new SolicitudCotizacionCambio("PRO", InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(mejora.Status, Is.True, mejora.Message);
            Assert.That(mejora.Value.CreditoNoConsumido, Is.Zero);
        }

        var solicitudes = new SolicitudesPlanPersonalizadoService(new EmpresasRepository(db), new SeguridadRepository(db), new SolicitudesPlanPersonalizadoRepository(db), TimeProvider.System);
        var solicitudSiguiente = await solicitudes.RegistrarAsync(10, titular.IdPublico, new SolicitudPlanPersonalizadoEntrada(Guid.NewGuid(), 2, 2, 100, false, "Segundo período"));
        var propuestaSiguiente = await servicio.ProponerAsync(titular.IdPublico, solicitudSiguiente.Value.Id, new PropuestaPersonalizadaEntrada(0, "PEN", InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, 2, 2, 100, false, "Cortesía al finalizar", DateTime.UtcNow.AddDays(1), "BASICO"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(propuestaSiguiente.Status, Is.True, propuestaSiguiente.Message);
            Assert.That((await servicio.AceptarAsync(10, titular.IdPublico, propuestaSiguiente.Value.Id, true)).Status, Is.True);
        }
        var ordenSiguiente = await servicio.CrearOrdenAsync(10, titular.IdPublico, propuestaSiguiente.Value.Id, Guid.NewGuid());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordenSiguiente.Status, Is.True, ordenSiguiente.Message);
            Assert.That(ordenSiguiente.Value.CambioAlFinalizar, Is.True);
            Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, ordenSiguiente.Value.IdPublico, true)).Status, Is.True);
        }
        Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, ordenSiguiente.Value.IdPublico, true)).Status, Is.True);
        var siguiente = await db.Set<PeriodoContratado>().SingleAsync(x => x.Id != periodo.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(siguiente.Inicio, Is.EqualTo(periodo.Fin));
            Assert.That(siguiente.Importe, Is.Zero);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una mejora inmediata que redondea a cero se aplica sin crear pago y conserva el historial.</summary>
    [Test]
    public async Task Mejora_inmediata_redondeada_a_cero_no_crea_pago()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        var ahora = DateTime.UtcNow;
        var titular = new Usuario { Id = 1, IdPublico = Guid.NewGuid(), Activo = true, MfaHabilitado = true };
        var cuenta = new Cuenta { Id = 1, Activo = true };
        var plan = new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", PrecioMensual = 39, PrecioAnual = 390, Activo = true };
        var anterior = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-30), FechaFin = ahora.AddSeconds(120) };
        var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = anterior, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Importe = 39, ValorParaCredito = 39, PrecioReferenciaCiclo = 39, Moneda = "PEN", Inicio = anterior.FechaInicio, Fin = anterior.FechaFin.Value };
        var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = titular.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100 };
        var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 59, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Mejora", Version = 1, VenceEl = ahora.AddDays(1), AceptadoEl = ahora.AddMinutes(-1), AceptadoPor = titular.IdPublico };
        db.AddRange(periodo, propuesta, titular, new Empresa { Id = 10, Cuenta = cuenta }, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true });
        await db.SaveChangesAsync();
        var repositorio = new SolicitudesPlanPersonalizadoRepository(db);
        var empresas = new EmpresasRepository(db);
        var seguridad = new SeguridadRepository(db);
        var simulador = new CotizacionPropuestaInmediataService(empresas, seguridad, new SuscripcionesRepository(db), repositorio, TimeProvider.System);
        var cotizacion = await simulador.ConsultarAsync(10, titular.IdPublico, solicitud.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cotizacion.Status, Is.True, cotizacion.Message);
            Assert.That(cotizacion.Value.ImporteReferencial, Is.Zero);
        }
        var servicio = new PropuestasPersonalizadasService(repositorio, empresas, seguridad, new UsuariosRepository(db), new SuscripcionesRepository(db), new AplicacionPagosRepository(db), new InvoiceSystemPE.Domain.Interfaces.OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var orden = await servicio.CrearOrdenInmediataAsync(10, titular.IdPublico, new OrdenInmediataPersonalizadaEntrada(Guid.NewGuid(), true, cotizacion.Value));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(orden.Status, Is.True, orden.Message);
            Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, orden.Value.IdPublico, true)).Status, Is.True);
        }
        Assert.That((await servicio.AplicarGratuitaAsync(10, titular.IdPublico, orden.Value.IdPublico, true)).Status, Is.True);
        var nuevo = await db.Set<PeriodoContratado>().SingleAsync(x => x.Id != periodo.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nuevo.Importe, Is.Zero);
            Assert.That(nuevo.Inicio, Is.EqualTo(cotizacion.Value.ConsultadoEl));
            Assert.That(nuevo.Fin, Is.EqualTo(periodo.Fin));
            Assert.That(anterior.FechaFin, Is.EqualTo(nuevo.Inicio));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Dos aplicaciones simultáneas conservan el período pagado y programan un único período gratuito.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Periodo_gratuito_programado_es_unico_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var ordenPagada = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = "Mensual", Importe = 39, ClaveIdempotencia = Guid.NewGuid() };
            var intentoPagado = new IntentoPago { Orden = ordenPagada, ReferenciaProveedor = "ord_test_original", AceptadoPor = titular.IdPublico, AceptadoEl = ahora.AddDays(-2), ExpiraEl = ahora.AddDays(-1) };
            var pago = new PagoVerificado { IntentoPago = intentoPagado, ReferenciaProveedor = "ord_test_original", Importe = 39, Moneda = "PEN", VerificadoEl = ahora.AddDays(-1) };
            var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
            var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, PagoVerificado = pago, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Importe = 39, ValorParaCredito = 39, PrecioReferenciaCiclo = 39, Moneda = "PEN", Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value };
            var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = titular.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100, SolicitadoEl = ahora };
            var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 0, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Cortesía", Version = 1, VenceEl = ahora.AddDays(1), CreadoEl = ahora, CreadoPor = titular.IdPublico, AceptadoEl = ahora, AceptadoPor = titular.IdPublico };
            db.AddRange(periodo, propuesta, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true });
            await db.SaveChangesAsync();
            var orden = await new SolicitudesPlanPersonalizadoRepository(db).CrearOrdenAsync(cuenta.Id, propuesta.IdPublico, titular.IdPublico, Guid.NewGuid(), ahora);
            Assert.That(orden, Is.Not.Null);
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var resultados = await Task.WhenAll(new AplicacionPagosRepository(primero).AplicarPropuestaGratuitaAsync(cuenta.Id, orden.IdPublico, titular.IdPublico, ahora), new AplicacionPagosRepository(segundo).AplicarPropuestaGratuitaAsync(cuenta.Id, orden.IdPublico, titular.IdPublico, ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0], Is.Not.Null);
                Assert.That(resultados[1].Id, Is.EqualTo(resultados[0].Id));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0].Inicio, Is.EqualTo(periodo.Fin));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.CuentaId == cuenta.Id), Is.EqualTo(2));
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
                Assert.That((await db.Set<PeriodoContratado>().AsNoTracking().SingleAsync(x => x.Id == periodo.Id)).Importe, Is.EqualTo(39));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos procesos crean y aplican una mejora inmediata una sola vez en SQL.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Mejora_inmediata_y_pago_concurrentes_son_unicos_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var ordenPagada = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = "Mensual", Importe = 39, ClaveIdempotencia = Guid.NewGuid() };
            var intentoPagado = new IntentoPago { Orden = ordenPagada, ReferenciaProveedor = "ord_test_original", AceptadoPor = titular.IdPublico, AceptadoEl = ahora.AddDays(-2), ExpiraEl = ahora.AddDays(-1) };
            var pago = new PagoVerificado { IntentoPago = intentoPagado, ReferenciaProveedor = "ord_test_original", Importe = 39, Moneda = "PEN", VerificadoEl = ahora.AddDays(-1) };
            var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-1), FechaFin = ahora.AddDays(29) };
            var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, PagoVerificado = pago, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Importe = 39, ValorParaCredito = 39, PrecioReferenciaCiclo = 39, Moneda = "PEN", Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value };
            var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = titular.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100, SolicitadoEl = ahora };
            var propuesta = new PropuestaPlanPersonalizado { Solicitud = solicitud, PlanBase = plan, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = 59, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Cortesía", Version = 1, VenceEl = ahora.AddDays(1), CreadoEl = ahora, CreadoPor = titular.IdPublico, AceptadoEl = ahora, AceptadoPor = titular.IdPublico };
            db.AddRange(periodo, propuesta, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true });
            await db.SaveChangesAsync();
            var calculo = CalculoMejoraPersonalizada.Calcular(periodo, propuesta, ahora);
            Assert.That(calculo, Is.Not.Null);
            var cotizacion = new InvoiceSystemPE.Domain.Interfaces.SolicitudOrdenPersonalizadaInmediata(cuenta.Id, propuesta.IdPublico, titular.IdPublico, Guid.NewGuid(), ahora, periodo.Fin, propuesta.Precio, calculo.Value.Credito, calculo.Value.Costo, calculo.Value.Costo - calculo.Value.Credito, ahora.AddMinutes(30));
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var ordenes = await Task.WhenAll(new SolicitudesPlanPersonalizadoRepository(primero).CrearOrdenInmediataAsync(cotizacion, ahora), new SolicitudesPlanPersonalizadoRepository(segundo).CrearOrdenInmediataAsync(cotizacion, ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ordenes[0], Is.Not.Null);
                Assert.That(ordenes[1].Id, Is.EqualTo(ordenes[0].Id));
            }
            IntentoPago NuevoIntento()
            {
                return new IntentoPago { OrdenContratacionId = ordenes[0].Id, AceptadoPor = titular.IdPublico, AceptadoEl = ahora, ExpiraEl = ahora.AddMinutes(30) };
            }

            await using var reservaUno = new AppDbContext(opciones, new EmpresaActual());
            await using var reservaDos = new AppDbContext(opciones, new EmpresaActual());
            var reservas = await Task.WhenAll(new IntentosPagoRepository(reservaUno).ReservarAsync(cuenta.Id, NuevoIntento()), new IntentosPagoRepository(reservaDos).ReservarAsync(cuenta.Id, NuevoIntento())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservas.Count(x => x == InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.Creada), Is.EqualTo(1));
                Assert.That(reservas.Count(x => x == InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.ExisteMismaOrden), Is.EqualTo(1));
            }
            var intento = await db.Set<IntentoPago>().SingleAsync(x => x.OrdenContratacionId == ordenes[0].Id);
            intento.ReferenciaProveedor = "ord_test_cambio";
            var pagoCambio = new PagoVerificado { IntentoPago = intento, ReferenciaProveedor = "ord_test_cambio", Importe = ordenes[0].Importe, Moneda = "PEN", VerificadoEl = ahora };
            db.Add(pagoCambio);
            await db.SaveChangesAsync();

            // La devolución se conoce después de reservar y registrar el nuevo pago.
            await db.Set<PagoVerificado>().Where(x => x.Id == pago.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.CentimosDevueltos, 100));
            await using (var revision = new AppDbContext(opciones, new EmpresaActual()))
            {
                Assert.That(await new AplicacionPagosRepository(revision).AplicarCambioAsync(cuenta.Id, pagoCambio.Id, ahora), Is.Null);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await db.Set<PagoVerificado>().AsNoTracking().AnyAsync(x => x.Id == pagoCambio.Id), Is.True);
                Assert.That(await db.Set<PeriodoContratado>().AsNoTracking().CountAsync(x => x.CuentaId == cuenta.Id), Is.EqualTo(1));
            }
            // Restablece solo los datos de la base temporal para verificar el caso sin devolución.
            await db.Set<PagoVerificado>().Where(x => x.Id == pago.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.CentimosDevueltos, 0));
            await using var tercero = new AppDbContext(opciones, new EmpresaActual());
            await using var cuarto = new AppDbContext(opciones, new EmpresaActual());
            var resultados = await Task.WhenAll(new AplicacionPagosRepository(tercero).AplicarCambioAsync(cuenta.Id, pagoCambio.Id, ahora), new AplicacionPagosRepository(cuarto).AplicarCambioAsync(cuenta.Id, pagoCambio.Id, ahora)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0], Is.Not.Null);
                Assert.That(resultados[1].Id, Is.EqualTo(resultados[0].Id));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0].Inicio, Is.EqualTo(ahora));
                Assert.That(resultados[0].Fin, Is.EqualTo(periodo.Fin));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.CuentaId == cuenta.Id), Is.EqualTo(2));
                Assert.That(await db.Set<OrdenContratacion>().CountAsync(x => x.PropuestaPersonalizadaId == propuesta.Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>La publicación y la aceptación simultáneas no permiten aceptar una versión reemplazada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Revision_y_aceptacion_concurrentes_conservan_una_version()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta temporal", CorreoContacto = "cuenta@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            var solicitud = new SolicitudPlanPersonalizado { Cuenta = cuenta, SolicitadoPor = titular.IdPublico, ClaveIdempotencia = Guid.NewGuid(), Empresas = 2, Usuarios = 2, ComprobantesMensuales = 100, SolicitadoEl = DateTime.UtcNow };
            db.AddRange(solicitud, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new PermisoPlataformaUsuario { Usuario = titular, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar });
            await db.SaveChangesAsync();
            PropuestaPlanPersonalizado Nueva(decimal precio)
            {
                return new PropuestaPlanPersonalizado { PlanBaseId = 2, CodigoPlanBase = "BASICO", NombrePlanBase = "Básico", Precio = precio, Moneda = "PEN", Ciclo = InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual, Condiciones = "Condiciones de prueba", VenceEl = DateTime.UtcNow.AddDays(1), CreadoEl = DateTime.UtcNow, CreadoPor = titular.IdPublico };
            }

            var vencida = Nueva(40);
            vencida.VenceEl = DateTime.UtcNow.AddSeconds(-1);
            Assert.That(await new SolicitudesPlanPersonalizadoRepository(db).ProponerAsync(solicitud.IdPublico, vencida), Is.Null);
            var precioAnterior = await db.Planes.Where(x => x.Id == 2).Select(x => x.PrecioMensual).SingleAsync();
            await db.Planes.Where(x => x.Id == 2).ExecuteUpdateAsync(x => x.SetProperty(p => p.PrecioMensual, 0));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new SolicitudesPlanPersonalizadoRepository(db).ProponerAsync(solicitud.IdPublico, Nueva(45)), Is.Null);
                Assert.That(await db.Set<PropuestaPlanPersonalizado>().CountAsync(), Is.Zero);
            }
            await db.Planes.Where(x => x.Id == 2).ExecuteUpdateAsync(x => x.SetProperty(p => p.PrecioMensual, precioAnterior));

            var publicada = await new SolicitudesPlanPersonalizadoRepository(db).ProponerAsync(solicitud.IdPublico, Nueva(50));
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var revision = new SolicitudesPlanPersonalizadoRepository(primero).ProponerAsync(solicitud.IdPublico, Nueva(60));
            var aceptacion = new SolicitudesPlanPersonalizadoRepository(segundo).AceptarPropuestaAsync(cuenta.Id, publicada.IdPublico, titular.IdPublico, DateTime.UtcNow);
            await Task.WhenAll((Task)revision, aceptacion).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await revision is not null) ^ (await aceptacion is not null), Is.True);
            var versiones = await db.Set<PropuestaPlanPersonalizado>().AsNoTracking().ToListAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(versiones.Count(x => x.ReemplazadaEl is null), Is.EqualTo(1));
                Assert.That(versiones.Any(x => x.ReemplazadaEl is not null && x.AceptadoEl is not null), Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class AnalizadorPrueba : InvoiceSystemPE.Domain.Interfaces.IAnalizadorArchivos
    {
        public bool EstaConfigurado()
        {
            return true;
        }

        public Task<InvoiceSystemPE.Domain.Interfaces.ResultadoAnalisisArchivo> AnalizarAsync(byte[] contenido, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(InvoiceSystemPE.Domain.Interfaces.ResultadoAnalisisArchivo.SinDetecciones);
        }
    }

    private sealed class AlmacenPrueba : InvoiceSystemPE.Domain.Interfaces.IAlmacenamientoArchivos
    {
        private readonly Dictionary<string, byte[]> archivos = [];

        public Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
        {
            archivos[ruta] = contenido;
            return Task.CompletedTask;
        }

        public Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(archivos.GetValueOrDefault(ruta));
        }
    }

    private sealed class PasarelaCargoPrueba : InvoiceSystemPE.Domain.Interfaces.IPasarelaCargos
    {
        private InvoiceSystemPE.Domain.Interfaces.CargoPasarela cargo;

        public bool Disponible()
        {
            return true;
        }

        public Task<InvoiceSystemPE.Domain.Interfaces.CargoPasarela> CrearAsync(InvoiceSystemPE.Domain.Interfaces.SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
        {
            var centimos = (long)(solicitud.Importe * 100);
            cargo = new InvoiceSystemPE.Domain.Interfaces.CargoPasarela("chr_test_" + Guid.NewGuid().ToString("N"), centimos, centimos, "PEN", solicitud.OrdenId, true, true, false, 0);
            return Task.FromResult(cargo);
        }

        public Task<InvoiceSystemPE.Domain.Interfaces.CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(cargo);
        }
    }

    private sealed class PasarelaPrueba : InvoiceSystemPE.Domain.Interfaces.IPasarelaOrdenes
    {
        private InvoiceSystemPE.Domain.Interfaces.OrdenPasarela orden;

        public bool Disponible()
        {
            return true;
        }

        public string ClavePublica()
        {
            return "pk_test_ficticia";
        }

        public Task<InvoiceSystemPE.Domain.Interfaces.OrdenPasarela> CrearAsync(InvoiceSystemPE.Domain.Interfaces.SolicitudOrdenPasarela solicitud, CancellationToken cancellationToken = default)
        {
            orden = new InvoiceSystemPE.Domain.Interfaces.OrdenPasarela("ord_test_" + Guid.NewGuid().ToString("N"), (long)(solicitud.Importe * 100), "PEN", solicitud.OrdenId.ToString("N"), "pending");
            return Task.FromResult(orden);
        }

        public Task<InvoiceSystemPE.Domain.Interfaces.OrdenPasarela> ConsultarAsync(string referencia, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(orden with { Estado = "paid" });
        }
    }

    private sealed class ClientePrueba : InvoiceSystemPE.Domain.Interfaces.IClienteActual
    {
        public string Ip { get { return null; } }
        public string Navegador { get { return null; } }
    }
}