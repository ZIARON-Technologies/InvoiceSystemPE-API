using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Prueba aislada del bloqueo de cuenta con SQL Server LocalDB.</summary>
[TestFixture]
public sealed class BloqueoCuentaSqlTests
{
    private sealed class AlmacenTemporal : IAlmacenamientoArchivos
    {
        public Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<byte[]>(null);
        }
    }

    /// <summary>Una orden no se crea cuando el solicitante deja de ser titular mientras espera el bloqueo.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Orden_no_se_crea_si_el_titular_pierde_acceso_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var planPrueba = await db.Planes.SingleAsync(x => x.Codigo == "PRUEBA");
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            var empresa = new Empresa { Cuenta = cuenta, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" };
            db.AddRange(empresa, new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true }, new Suscripcion { Cuenta = cuenta, Plan = planPrueba, Estado = EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow.AddDays(-1), FinPrueba = DateTime.UtcNow.AddDays(10) });
            await db.SaveChangesAsync();
            await using var bloqueo = new AppDbContext(opciones, new EmpresaActual());
            await using var operacion = new AppDbContext(opciones, new EmpresaActual());
            var empresas = new EmpresasRepository(operacion);
            var seguridad = new SeguridadRepository(operacion);
            var suscripciones = new SuscripcionesRepository(operacion);
            var cupones = new CuponesRepository(operacion);
            var cotizacion = new CotizacionPlanesService(empresas, seguridad, suscripciones, TimeProvider.System);
            var cambios = new CotizacionCambioService(empresas, seguridad, suscripciones, TimeProvider.System, cupones);
            var servicio = new OrdenesContratacionService(empresas, seguridad, suscripciones, new OrdenesContratacionRepository(operacion), new AplicacionPagosRepository(operacion), cupones, cotizacion, cambios, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            await using var tx = await bloqueo.Database.BeginTransactionAsync();
            await bloqueo.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
            var pendiente = servicio.CrearAsync(empresa.Id, titular.IdPublico, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
            await Task.Delay(150);
            Assert.That(pendiente.IsCompleted, Is.False);
            await bloqueo.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, false));
            await tx.CommitAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await pendiente.WaitAsync(TimeSpan.FromSeconds(20))).Status, Is.False);
                Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
            }
            await db.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, true));
            var autorizada = await servicio.CrearAsync(empresa.Id, titular.IdPublico, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(autorizada.Status, Is.True, autorizada.Message);
                Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.EqualTo(1));
            }
            await using (var bloqueoAceptacion = new AppDbContext(opciones, new EmpresaActual()))
            await using (var txAceptacion = await bloqueoAceptacion.Database.BeginTransactionAsync())
            {
                await bloqueoAceptacion.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var aceptacion = servicio.AceptarCambioAsync(empresa.Id, titular.IdPublico, autorizada.Value.IdPublico, new SolicitudAceptacionCambio(true, autorizada.Value));
                await Task.Delay(150);
                Assert.That(aceptacion.IsCompleted, Is.False);
                await bloqueoAceptacion.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, false));
                await txAceptacion.CommitAsync();
                Assert.That((await aceptacion.WaitAsync(TimeSpan.FromSeconds(20))).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
            }
            await db.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, true));
            var ordenGuardada = await db.Set<OrdenContratacion>().SingleAsync();
            var destino = new DestinoTransferencia { EntidadFinanciera = new EntidadFinanciera { Codigo = "BANCO", Nombre = "Banco" }, Entidad = "Banco", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" };
            db.Add(destino);
            await db.SaveChangesAsync();
            await using var bloqueoPrecio = new AppDbContext(opciones, new EmpresaActual());
            await using var reserva = new AppDbContext(opciones, new EmpresaActual());
            await using var carga = new AppDbContext(opciones, new EmpresaActual());
            await using var txPrecio = await bloqueoPrecio.Database.BeginTransactionAsync();
            await bloqueoPrecio.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
            var intento = new IntentoPago { OrdenContratacionId = ordenGuardada.Id, AceptadoPor = titular.IdPublico, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddMinutes(10), Estado = EstadoIntentoPago.Preparando };
            var reservaPendiente = new IntentosPagoRepository(reserva).ReservarAsync(cuenta.Id, intento);
            var voucher = new VoucherTransferencia { CuentaId = cuenta.Id, OrdenContratacionId = ordenGuardada.Id, DestinoTransferenciaId = destino.Id, EnviadoPor = titular.IdPublico, Ruta = "prueba", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8 };
            var voucherPendiente = new VouchersTransferenciaRepository(carga, new AlmacenTemporal()).RegistrarAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
            await Task.Delay(150);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservaPendiente.IsCompleted, Is.False);
                Assert.That(voucherPendiente.IsCompleted, Is.False);
            }
            await bloqueoPrecio.Planes.Where(x => x.Codigo == "BASICO").ExecuteUpdateAsync(x => x.SetProperty(plan => plan.PrecioMensual, 45m));
            await txPrecio.CommitAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await reservaPendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(ResultadoReservaPago.ExisteOtraOrdenPendiente));
                Assert.That(await voucherPendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.Null);
                Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
                Assert.That(await db.Set<VoucherTransferencia>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Las confirmaciones concurrentes de un cupón gratuito crean un único período.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Cupon_gratuito_concurrente_se_aplica_una_vez_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var ahora = DateTime.UtcNow;
            var planPrueba = await db.Planes.SingleAsync(x => x.Codigo == "PRUEBA");
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true });
            db.Suscripciones.Add(new Suscripcion { Cuenta = cuenta, PlanId = planPrueba.Id, Estado = EstadoSuscripcion.Prueba, FechaInicio = ahora.AddDays(-1), FinPrueba = ahora.AddDays(10) });
            db.Set<CuponPromocional>().Add(new CuponPromocional { Codigo = "GRATIS", Porcentaje = 100, VigenteDesde = ahora.AddMinutes(-1), VigenteHasta = ahora.AddHours(1), DuracionMeses = 3, MaxUsos = 1 });
            await db.SaveChangesAsync();
            var reserva = await new CuponesRepository(db).ReservarOrdenAsync(new SolicitudReservaCupon(cuenta.Id, titular.IdPublico, "BASICO", CicloFacturacion.Mensual, "GRATIS", 39, 39, Guid.NewGuid(), ahora.AddMinutes(30)));
            Assert.That(reserva, Is.Not.Null);
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());

            var periodos = await Task.WhenAll(new AplicacionPagosRepository(primero).AplicarCuponSinCobroAsync(cuenta.Id, reserva.Orden.IdPublico, titular.IdPublico, DateTime.UtcNow), new AplicacionPagosRepository(segundo).AplicarCuponSinCobroAsync(cuenta.Id, reserva.Orden.IdPublico, titular.IdPublico, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periodos[0], Is.Not.Null);
                Assert.That(periodos[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periodos[0].Id, Is.EqualTo(periodos[1].Id));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.OrdenCambioSinCobroId == reserva.OrdenId), Is.EqualTo(1));
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
            }

            var origen = await db.Set<PeriodoContratado>().AsNoTracking().SingleAsync(x => x.Id == periodos[0].Id);
            var plan = await db.Planes.AsNoTracking().SingleAsync(x => x.Codigo == "BASICO");
            var renovacion = new OrdenContratacion { CuentaId = cuenta.Id, PlanId = plan.Id, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = 0, ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = true, InicioPropuesto = origen.Fin, FinPropuesto = origen.Fin.AddMonths(1), CreditoPropuesto = 0, CostoPropuesto = plan.PrecioMensual, DescuentoPromocional = plan.PrecioMensual, PrecioPeriodoPropuesto = plan.PrecioMensual, CotizacionVenceEl = DateTime.UtcNow.AddMinutes(5), CambioAceptadoEl = DateTime.UtcNow, CambioAceptadoPor = titular.IdPublico, MaxEmpresas = plan.MaxEmpresas, MaxUsuarios = plan.MaxUsuarios, MaxComprobantesMes = plan.MaxComprobantesMes, PermiteApi = plan.PermiteApi };
            db.Set<OrdenContratacion>().Add(renovacion);
            await db.SaveChangesAsync();
            await using var renovadorA = new AppDbContext(opciones, new EmpresaActual());
            await using var renovadorB = new AppDbContext(opciones, new EmpresaActual());
            var renovados = await Task.WhenAll(new AplicacionPagosRepository(renovadorA).AplicarCambioSinCobroAsync(cuenta.Id, renovacion.IdPublico, titular.IdPublico, DateTime.UtcNow), new AplicacionPagosRepository(renovadorB).AplicarCambioSinCobroAsync(cuenta.Id, renovacion.IdPublico, titular.IdPublico, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renovados[0], Is.Not.Null);
                Assert.That(renovados[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renovados[0].Id, Is.EqualTo(renovados[1].Id));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.OrdenCambioSinCobroId == renovacion.Id), Is.EqualTo(1));
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.renovacion.sin-cobro"), Is.EqualTo(1));
                Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos revisiones simultáneas de una transferencia con cupón generan una sola activación.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Aprobacion_concurrente_de_voucher_con_cupon_es_unica_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var ahora = DateTime.UtcNow;
            var planPrueba = await db.Planes.SingleAsync(x => x.Codigo == "PRUEBA");
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            var titular = new Usuario { Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            var operador = new Usuario { Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = titular, EsPropietario = true });
            db.Usuarios.Add(operador);
            db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { Usuario = operador, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosResolver });
            db.Suscripciones.Add(new Suscripcion { Cuenta = cuenta, PlanId = planPrueba.Id, Estado = EstadoSuscripcion.Prueba, FechaInicio = ahora.AddDays(-1), FinPrueba = ahora.AddDays(10) });
            db.Set<CuponPromocional>().Add(new CuponPromocional { Codigo = "PROMO", Porcentaje = 10, VigenteDesde = ahora.AddMinutes(-1), VigenteHasta = ahora.AddHours(1), DuracionMeses = 1, MaxUsos = 1 });
            var banco = new EntidadFinanciera { Codigo = "BANCO", Nombre = "Entidad de prueba", Activa = true };
            var otroBanco = new EntidadFinanciera { Codigo = "BANCO-OTRO", Nombre = "Otra entidad", Activa = true };
            db.Set<EntidadFinanciera>().AddRange(banco, otroBanco);
            await db.SaveChangesAsync();
            var redencion = await new CuponesRepository(db).ReservarOrdenAsync(new SolicitudReservaCupon(cuenta.Id, titular.IdPublico, "BASICO", CicloFacturacion.Mensual, "PROMO", 39, 3.90m, Guid.NewGuid(), ahora.AddMinutes(30)));
            Assert.That(redencion, Is.Not.Null);
            var almacenamiento = new AlmacenTemporal();
            var destino = new DestinoTransferencia { EntidadFinanciera = banco, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" };
            db.Add(destino);
            await db.SaveChangesAsync();
            var voucher = new VoucherTransferencia { CuentaId = cuenta.Id, OrdenContratacionId = redencion.OrdenId, DestinoTransferenciaId = destino.Id, Ruta = "ficticio", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = titular.IdPublico };
            await using (var bloqueoTitular = new AppDbContext(opciones, new EmpresaActual()))
            await using (var registroSinTitular = new AppDbContext(opciones, new EmpresaActual()))
            await using (var txTitular = await bloqueoTitular.Database.BeginTransactionAsync())
            {
                await bloqueoTitular.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var pendiente = new VouchersTransferenciaRepository(registroSinTitular, almacenamiento).RegistrarAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
                await Task.Delay(150);
                Assert.That(pendiente.IsCompleted, Is.False);
                await bloqueoTitular.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, false));
                await txTitular.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(await pendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.Null);
                    Assert.That(await db.Set<VoucherTransferencia>().CountAsync(), Is.Zero);
                }
            }
            await db.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, true));

            await using (var bloqueoDestino = new AppDbContext(opciones, new EmpresaActual()))
            await using (var registro = new AppDbContext(opciones, new EmpresaActual()))
            await using (var transaccion = await bloqueoDestino.Database.BeginTransactionAsync())
            {
                await bloqueoDestino.Set<DestinoTransferencia>().FromSql($"SELECT * FROM [DestinoTransferencia] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {destino.Id}").SingleAsync();
                var pendiente = new VouchersTransferenciaRepository(registro, almacenamiento).RegistrarAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
                await Task.Delay(150);
                Assert.That(pendiente.IsCompleted, Is.False);
                await bloqueoDestino.Set<DestinoTransferencia>().Where(x => x.Id == destino.Id).ExecuteUpdateAsync(x => x.SetProperty(d => d.Activo, false));
                await transaccion.CommitAsync();
                Assert.That(await pendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.Not.Null);
            }

            await using (var bloqueador = new AppDbContext(opciones, new EmpresaActual()))
            await using (var revisionBloqueada = new AppDbContext(opciones, new EmpresaActual()))
            await using (var txPermiso = await bloqueador.Database.BeginTransactionAsync())
            {
                await bloqueador.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var pendiente = new VouchersTransferenciaRepository(revisionBloqueada, almacenamiento).ResolverAsync(voucher.IdPublico, operador.IdPublico, true, "Abono confirmado", banco.Id, new string('E', 64), 35.10m, DateTime.UtcNow);
                await Task.Delay(150);
                Assert.That(pendiente.IsCompleted, Is.False);
                await bloqueador.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, false));
                await txPermiso.CommitAsync();
                Assert.That(await pendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(ResultadoResolucionVoucher.Conflicto));
            }
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.VoucherTransferenciaId == voucher.Id), Is.Zero);
            await db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, true));

            var rechazo = await new VouchersTransferenciaRepository(db, almacenamiento).ResolverAsync(voucher.IdPublico, operador.IdPublico, true, "Abono confirmado", otroBanco.Id, new string('C', 64), 35.10m, DateTime.UtcNow);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rechazo, Is.EqualTo(ResultadoResolucionVoucher.Conflicto));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.VoucherTransferenciaId == voucher.Id), Is.Zero);
            }

            var (Items, _) = await new VouchersTransferenciaRepository(db, almacenamiento).ListarPendientesAsync(1, 20);
            Assert.That(Items.Single().DestinoTransferencia.Activo, Is.False);
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());

            var resultados = await Task.WhenAll(new VouchersTransferenciaRepository(primero, almacenamiento).ResolverAsync(voucher.IdPublico, operador.IdPublico, true, "Abono confirmado", banco.Id, new string('B', 64), 35.10m, DateTime.UtcNow), new VouchersTransferenciaRepository(segundo, almacenamiento).ResolverAsync(voucher.IdPublico, operador.IdPublico, true, "Abono confirmado", banco.Id, new string('B', 64), 35.10m, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x == ResultadoResolucionVoucher.Resuelto), Is.EqualTo(1));
                Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.VoucherTransferenciaId == voucher.Id), Is.EqualTo(1));
                Assert.That(await db.Set<RedencionCupon>().AsNoTracking().SingleAsync(x => x.Id == redencion.Id), Has.Property(nameof(RedencionCupon.Estado)).EqualTo(EstadoRedencionCupon.Aplicada));
                Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos cuentas no pueden reservar simultáneamente el último uso de un cupón.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Ultimo_cupo_de_cupon_se_reserva_una_vez_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var preparacion = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await preparacion.Database.EnsureCreatedAsync();
            var ahora = DateTime.UtcNow;
            var planPrueba = await preparacion.Planes.SingleAsync(x => x.Codigo == "PRUEBA");
            var cuentas = new List<Cuenta>();
            var usuarios = new List<Usuario>();
            for (var i = 0; i < 2; i++)
            {
                var cuenta = new Cuenta { Nombre = $"Cuenta {i}", CorreoContacto = $"prueba{i}@example.invalid", Activo = true };
                var usuario = new Usuario { Correo = $"prueba{i}@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
                preparacion.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
                preparacion.Suscripciones.Add(new Suscripcion { Cuenta = cuenta, PlanId = planPrueba.Id, Estado = EstadoSuscripcion.Prueba, FechaInicio = ahora.AddDays(-1), FinPrueba = ahora.AddDays(10) });
                cuentas.Add(cuenta);
                usuarios.Add(usuario);
            }

            preparacion.Set<CuponPromocional>().Add(new CuponPromocional { Codigo = "ULTIMO", Porcentaje = 10, VigenteDesde = ahora.AddMinutes(-1), VigenteHasta = ahora.AddHours(1), DuracionMeses = 1, MaxUsos = 1 });
            await preparacion.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            SolicitudReservaCupon Solicitud(int i) => new(cuentas[i].Id, usuarios[i].IdPublico, "BASICO", CicloFacturacion.Mensual, "ULTIMO", 39, 3.90m, Guid.NewGuid(), ahora.AddMinutes(30));

            var resultados = await Task.WhenAll(new CuponesRepository(primero).ReservarOrdenAsync(Solicitud(0)), new CuponesRepository(segundo).ReservarOrdenAsync(Solicitud(1))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x is not null), Is.EqualTo(1));
                Assert.That(await preparacion.Set<RedencionCupon>().CountAsync(x => x.Estado == EstadoRedencionCupon.Reservada), Is.EqualTo(1));
                Assert.That(await preparacion.Set<OrdenContratacion>().CountAsync(), Is.EqualTo(1));
                Assert.That(await preparacion.Set<IntentoPago>().CountAsync(), Is.Zero);
            }

            var redencion = await preparacion.Set<RedencionCupon>().AsNoTracking().SingleAsync();
            var titular = usuarios[cuentas.FindIndex(x => x.Id == redencion.CuentaId)];
            var intento = new IntentoPago { OrdenContratacionId = redencion.OrdenId, Estado = EstadoIntentoPago.Preparando, ExpiraEl = redencion.ReservaVenceEl.Value, AceptadoPor = titular.IdPublico, AceptadoEl = DateTime.UtcNow };
            Assert.That(await new IntentosPagoRepository(preparacion).ReservarAsync(redencion.CuentaId, intento), Is.EqualTo(ResultadoReservaPago.Creada));
            var orden = await preparacion.Set<OrdenContratacion>().AsNoTracking().SingleAsync(x => x.Id == redencion.OrdenId);
            var pago = new PagoVerificado { IntentoPagoId = intento.Id, ReferenciaProveedor = "ord_test_cupon", Importe = orden.Importe, Moneda = "PEN", VerificadoEl = DateTime.UtcNow };
            preparacion.Set<PagoVerificado>().Add(pago);
            await preparacion.SaveChangesAsync();
            await using var aplicacionA = new AppDbContext(opciones, new EmpresaActual());
            await using var aplicacionB = new AppDbContext(opciones, new EmpresaActual());

            var periodos = await Task.WhenAll(new AplicacionPagosRepository(aplicacionA).AplicarDesdePruebaAsync(redencion.CuentaId, pago.Id, DateTime.UtcNow), new AplicacionPagosRepository(aplicacionB).AplicarDesdePruebaAsync(redencion.CuentaId, pago.Id, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periodos[0], Is.Not.Null);
                Assert.That(periodos[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periodos[0].Id, Is.EqualTo(periodos[1].Id));
                Assert.That(await preparacion.Set<PeriodoContratado>().CountAsync(x => x.PagoVerificadoId == pago.Id), Is.EqualTo(1));
                Assert.That(await preparacion.Set<RedencionCupon>().AsNoTracking().SingleAsync(x => x.Id == redencion.Id), Has.Property(nameof(RedencionCupon.Estado)).EqualTo(EstadoRedencionCupon.Aplicada));
                Assert.That(await preparacion.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
            }
        }
        finally
        {
            await preparacion.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos ediciones con la misma versión no sobrescriben los beneficios entre sí.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Beneficios_concurrentes_aceptan_una_sola_version_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var preparacion = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await preparacion.Database.EnsureCreatedAsync();
            var operador = new Usuario { Correo = "planes@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true, MfaHabilitado = true };
            preparacion.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { Usuario = operador, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar });
            await preparacion.SaveChangesAsync();
            var version = (await preparacion.Planes.AsNoTracking().SingleAsync(x => x.Codigo == "BASICO")).ModificadoEl;
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var a = new CambiosBeneficiosPlan(version, ["Beneficio A"]);
            var b = new CambiosBeneficiosPlan(version, ["Beneficio B"]);
            Auditoria Audit() => new() { UsuarioId = operador.Id, Accion = "plataforma.planes.beneficios", Entidad = nameof(Plan), EntidadId = "BASICO", Fecha = DateTime.UtcNow };

            await preparacion.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, false));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new PlanesComercialesRepository(primero).ActualizarBeneficiosAsync("BASICO", a, Audit()), Is.False);
                Assert.That(await preparacion.Auditorias.CountAsync(x => x.Accion == "plataforma.planes.beneficios"), Is.Zero);
            }
            await preparacion.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == operador.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Activo, true));

            var resultados = await Task.WhenAll(new PlanesComercialesRepository(primero).ActualizarBeneficiosAsync("BASICO", a, Audit()), new PlanesComercialesRepository(segundo).ActualizarBeneficiosAsync("BASICO", b, Audit())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(x => x), Is.EqualTo(1));
                Assert.That(await preparacion.Auditorias.CountAsync(x => x.Accion == "plataforma.planes.beneficios"), Is.EqualTo(1));
            }
            var beneficios = await preparacion.Set<PlanBeneficio>().Where(x => x.Plan.Codigo == "BASICO").Select(x => x.Texto).ToListAsync();
            Assert.That(beneficios, Has.Count.EqualTo(1));
            Assert.That(beneficios.Single(), Is.AnyOf("Beneficio A", "Beneficio B"));
        }
        finally
        {
            await preparacion.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>La aplicación concurrente de un pago confirmado solo programa un período.</summary>
    [TestCase(0)]
    [TestCase(10)]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Pago_de_cambio_concurrente_se_aplica_una_sola_vez_en_sql(int porcentajeDescuento)
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var preparacion = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await preparacion.Database.EnsureCreatedAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
            var usuario = new Usuario { Correo = "prueba@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            preparacion.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
            var planOrigen = await preparacion.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var planDestino = await preparacion.Planes.SingleAsync(x => x.Codigo == "PRO");
            var ordenOrigen = new OrdenContratacion { Cuenta = cuenta, PlanId = planOrigen.Id, CodigoPlan = planOrigen.Codigo, NombrePlan = planOrigen.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = planOrigen.PrecioMensual, ClaveIdempotencia = Guid.NewGuid() };
            var voucher = new VoucherTransferencia { DestinoTransferencia = new DestinoTransferencia { EntidadFinanciera = new EntidadFinanciera { Codigo = $"B-{Guid.NewGuid():N}", Nombre = $"Banco {Guid.NewGuid():N}" }, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" }, Cuenta = cuenta, Orden = ordenOrigen, Ruta = "prueba", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = usuario.IdPublico, PendienteRevision = false, Aprobado = true };
            var inicio = ahora.AddDays(-10);
            var fin = ahora.AddDays(20);
            var suscripcion = new Suscripcion { Cuenta = cuenta, PlanId = planOrigen.Id, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = fin };
            var origen = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, VoucherTransferencia = voucher, CodigoPlan = planOrigen.Codigo, NombrePlan = planOrigen.Nombre, Ciclo = CicloFacturacion.Mensual, Importe = planOrigen.PrecioMensual, Moneda = "PEN", Inicio = inicio, Fin = fin };
            preparacion.Set<PeriodoContratado>().Add(origen);
            await preparacion.SaveChangesAsync();
            var descuento = decimal.Round(planDestino.PrecioAnual * porcentajeDescuento / 100m, 2, MidpointRounding.AwayFromZero);
            var importe = planDestino.PrecioAnual - descuento;
            var cambio = new OrdenContratacion { CuentaId = cuenta.Id, PlanId = planDestino.Id, CodigoPlan = planDestino.Codigo, NombrePlan = planDestino.Nombre, Ciclo = CicloFacturacion.Anual.ToString(), Importe = importe, ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = true, InicioPropuesto = fin, FinPropuesto = fin.AddYears(1), CreditoPropuesto = 0, CostoPropuesto = planDestino.PrecioAnual, DescuentoPromocional = descuento, PrecioPeriodoPropuesto = planDestino.PrecioAnual, CotizacionVenceEl = ahora.AddMinutes(5), CambioAceptadoEl = ahora, CambioAceptadoPor = usuario.IdPublico };
            var intento = new IntentoPago { Orden = cambio, AceptadoPor = usuario.IdPublico, AceptadoEl = ahora, ExpiraEl = ahora.AddMinutes(5) };
            var pago = new PagoVerificado { IntentoPago = intento, ReferenciaProveedor = "ord_test_ficticia", Importe = importe, Moneda = "PEN", VerificadoEl = ahora };
            preparacion.Set<PagoVerificado>().Add(pago);
            await preparacion.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());

            var resultados = await Task.WhenAll(new AplicacionPagosRepository(primero).AplicarCambioAsync(cuenta.Id, pago.Id, DateTime.UtcNow), new AplicacionPagosRepository(segundo).AplicarCambioAsync(cuenta.Id, pago.Id, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0], Is.Not.Null);
                Assert.That(resultados[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0].Id, Is.EqualTo(resultados[1].Id));
                Assert.That(resultados[0].ValorParaCredito, Is.EqualTo(importe));
                Assert.That(resultados[0].PrecioReferenciaCiclo, Is.EqualTo(planDestino.PrecioAnual));
                Assert.That(await preparacion.Set<PeriodoContratado>().CountAsync(x => x.PagoVerificadoId == pago.Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await preparacion.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos solicitudes de cambio sin cobro crean una sola transición y una sola auditoría.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Cambio_sin_cobro_concurrente_es_idempotente_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var preparacion = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await preparacion.Database.EnsureCreatedAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true };
            var usuario = new Usuario { Correo = "prueba@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
            preparacion.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
            var planOrigen = await preparacion.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var planDestino = await preparacion.Planes.SingleAsync(x => x.Codigo == "PRO");
            var ordenOrigen = new OrdenContratacion { Cuenta = cuenta, PlanId = planOrigen.Id, CodigoPlan = planOrigen.Codigo, NombrePlan = planOrigen.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = planOrigen.PrecioMensual, ClaveIdempotencia = Guid.NewGuid() };
            var voucher = new VoucherTransferencia { DestinoTransferencia = new DestinoTransferencia { EntidadFinanciera = new EntidadFinanciera { Codigo = $"B-{Guid.NewGuid():N}", Nombre = $"Banco {Guid.NewGuid():N}" }, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" }, Cuenta = cuenta, Orden = ordenOrigen, Ruta = "prueba", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = usuario.IdPublico, PendienteRevision = false, Aprobado = true };
            var inicio = ahora.AddDays(-30);
            var fin = ahora.AddSeconds(45);
            var suscripcion = new Suscripcion { Cuenta = cuenta, PlanId = planOrigen.Id, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = fin };
            var origen = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, VoucherTransferencia = voucher, CodigoPlan = planOrigen.Codigo, NombrePlan = planOrigen.Nombre, Ciclo = CicloFacturacion.Mensual, Importe = planOrigen.PrecioMensual, Moneda = "PEN", MaxEmpresas = planOrigen.MaxEmpresas, MaxUsuarios = planOrigen.MaxUsuarios, MaxComprobantesMes = planOrigen.MaxComprobantesMes, PermiteApi = planOrigen.PermiteApi, Inicio = inicio, Fin = fin };
            preparacion.Set<PeriodoContratado>().Add(origen);
            await preparacion.SaveChangesAsync();
            var cambio = new OrdenContratacion { CuentaId = cuenta.Id, PlanId = planDestino.Id, CodigoPlan = planDestino.Codigo, NombrePlan = planDestino.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), Importe = 0, ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = false, InicioPropuesto = ahora, FinPropuesto = fin, CreditoPropuesto = 0, CostoPropuesto = 0, PrecioPeriodoPropuesto = planDestino.PrecioMensual, CotizacionVenceEl = fin, CambioAceptadoEl = ahora, CambioAceptadoPor = usuario.IdPublico, MaxEmpresas = planDestino.MaxEmpresas, MaxUsuarios = planDestino.MaxUsuarios, MaxComprobantesMes = planDestino.MaxComprobantesMes, PermiteApi = planDestino.PermiteApi };
            preparacion.Set<OrdenContratacion>().Add(cambio);
            await preparacion.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());

            var resultados = await Task.WhenAll(new AplicacionPagosRepository(primero).AplicarCambioSinCobroAsync(cuenta.Id, cambio.IdPublico, usuario.IdPublico, DateTime.UtcNow), new AplicacionPagosRepository(segundo).AplicarCambioSinCobroAsync(cuenta.Id, cambio.IdPublico, usuario.IdPublico, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0], Is.Not.Null);
                Assert.That(resultados[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados[0].Id, Is.EqualTo(resultados[1].Id));
                Assert.That(await preparacion.Set<PeriodoContratado>().CountAsync(x => x.OrdenCambioSinCobroId == cambio.Id), Is.EqualTo(1));
                Assert.That(await preparacion.Auditorias.CountAsync(x => x.Accion == "suscripcion.cambio.sin-cobro"), Is.EqualTo(1));
                Assert.That(await preparacion.Set<PagoVerificado>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await preparacion.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos operaciones sobre una cuenta se ejecutan secuencialmente.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Bloqueo_serializa_operaciones_de_la_misma_cuenta()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var preparacion = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await preparacion.Database.EnsureCreatedAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta de prueba", CorreoContacto = "prueba@example.invalid", Activo = true };
            preparacion.Cuentas.Add(cuenta);
            await preparacion.SaveChangesAsync();
            await using var primero = new AppDbContext(opciones, new EmpresaActual());
            await using var segundo = new AppDbContext(opciones, new EmpresaActual());
            var inicio = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var entroSegundo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var operacion1 = new EmpresasRepository(primero).EjecutarConBloqueoCuentaAsync(cuenta.Id, async () =>
            {
                var existentes = await primero.Empresas.CountAsync(x => x.CuentaId == cuenta.Id);
                if (existentes != 0)
                {
                    return false;
                }

                primero.Empresas.Add(new Empresa { CuentaId = cuenta.Id, Ruc = "20131312955", RazonSocial = "Empresa de prueba", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" });
                await primero.SaveChangesAsync();
                inicio.SetResult();
                await liberar.Task.WaitAsync(TimeSpan.FromSeconds(15));
                return true;
            });
            await inicio.Task.WaitAsync(TimeSpan.FromSeconds(15));
            async Task<bool> ConsultarConBloqueoDeEmisionAsync()
            {
                var repositorio = new ComprobantesRepository(segundo);
                await using var transaccion = await repositorio.IniciarTransaccionAsync();
                await repositorio.BloquearCuentaAsync(cuenta.Id);
                entroSegundo.TrySetResult();
                var disponible = await segundo.Empresas.CountAsync(x => x.CuentaId == cuenta.Id) == 0;
                await transaccion.ConfirmarAsync();

                return disponible;
            }

            var operacion2 = ConsultarConBloqueoDeEmisionAsync();
            try
            {
                await Assert.ThrowsAsync<TimeoutException>(async () => await entroSegundo.Task.WaitAsync(TimeSpan.FromMilliseconds(500)));
            }
            finally
            {
                liberar.TrySetResult();
            }

            await Task.WhenAll(operacion1, operacion2).WaitAsync(TimeSpan.FromSeconds(15));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(entroSegundo.Task.IsCompletedSuccessfully, Is.True);
                Assert.That(operacion1.Result, Is.True);
                Assert.That(operacion2.Result, Is.False);
            }
        }
        finally
        {
            await preparacion.Database.EnsureDeletedAsync();
        }
    }
}