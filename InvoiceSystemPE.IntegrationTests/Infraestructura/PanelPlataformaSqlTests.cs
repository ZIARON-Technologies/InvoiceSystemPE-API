using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica consultas administrativas con el modelo relacional real.</summary>
[TestFixture]
public sealed class PanelPlataformaSqlTests
{
    /// <summary>La consulta recupera únicamente los períodos de la cuenta incluso si está inactiva.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Historial_de_periodos_se_pagina_y_aisla_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var primera = new Cuenta { Nombre = "Primera", CorreoContacto = "primera@example.invalid", Activo = false };
            var segunda = new Cuenta { Nombre = "Segunda", CorreoContacto = "segunda@example.invalid" };
            var ahora = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 3; i++)
            {
                var cuenta = i == 2 ? segunda : primera;
                var inicio = ahora.AddMonths(i - 2);
                var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = inicio.AddMonths(1) };
                var orden = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid() };
                var intento = new IntentoPago { Orden = orden, ExpiraEl = ahora.AddDays(1) };
                var pago = new PagoVerificado { IntentoPago = intento, ReferenciaProveedor = $"prueba-{i}", Importe = 10 + i, Moneda = "PEN", VerificadoEl = ahora.AddMinutes(i), RevisionRequerida = i == 1, CentimosDevueltos = i == 1 ? 100 : 0 };
                var periodo = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, OrdenCambioSinCobro = orden, CodigoPlan = $"PLAN-{i + 1}", NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Moneda = "PEN", Inicio = inicio, Fin = inicio.AddMonths(1), Importe = 0 };
                if (i == 0)
                {
                    periodo.OrdenCambioSinCobro = null;
                    periodo.PagoVerificado = pago;
                }

                db.AddRange(periodo, pago);
                db.Add(new VoucherTransferencia { DestinoTransferencia = new DestinoTransferencia { EntidadFinanciera = new EntidadFinanciera { Codigo = $"B-{Guid.NewGuid():N}", Nombre = $"Banco {Guid.NewGuid():N}" }, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" }, Cuenta = cuenta, Orden = orden, Ruta = $"transferencias/prueba-{i}", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = Guid.NewGuid(), PendienteRevision = false, Aprobado = i == 1, ResueltoEl = ahora.AddMinutes(i), ResueltoPor = Guid.NewGuid(), MotivoResolucion = $"Revisión {i}" });
            }

            await db.SaveChangesAsync();
            var repo = new PanelPlataformaRepository(db);
            var (Existe, Items, Total) = await repo.ListarPeriodosCuentaAsync(primera.IdPublico, 1, 1);
            var pagina2 = await repo.ListarPeriodosCuentaAsync(primera.IdPublico, 2, 1);
            var ajena = await repo.ListarPeriodosCuentaAsync(segunda.IdPublico, 1, 20);
            var ausente = await repo.ListarPeriodosCuentaAsync(Guid.NewGuid(), 1, 20);
            var pagos1 = await repo.ListarPagosCuentaAsync(primera.IdPublico, 1, 1);
            var pagos2 = await repo.ListarPagosCuentaAsync(primera.IdPublico, 2, 1);
            var pagosAjenos = await repo.ListarPagosCuentaAsync(segunda.IdPublico, 1, 20);
            var pagosAusentes = await repo.ListarPagosCuentaAsync(Guid.NewGuid(), 1, 20);
            var ordenesPropias = await new OrdenesContratacionRepository(db).ListarAsync(primera.Id, 1, 20);
            var repoVouchers = new VouchersTransferenciaRepository(db, null);
            var resueltos = await repoVouchers.ListarResueltosAsync(primera.IdPublico, null, 1, 1);
            var rechazados = await repoVouchers.ListarResueltosAsync(primera.IdPublico, false, 1, 20);
            var aprobados = await repoVouchers.ListarResueltosAsync(primera.IdPublico, true, 1, 20);
            var ajenos = await repoVouchers.ListarResueltosAsync(segunda.IdPublico, false, 1, 20);
            var ordenFutura = new OrdenContratacion { Cuenta = segunda, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid() };
            var suscripcionFutura = new Suscripcion { Cuenta = segunda, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(1), FechaFin = ahora.AddMonths(1) };
            db.Add(new PeriodoContratado { Cuenta = segunda, Suscripcion = suscripcionFutura, OrdenCambioSinCobro = ordenFutura, CodigoPlan = "FUTURO", NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Moneda = "PEN", Inicio = suscripcionFutura.FechaInicio, Fin = suscripcionFutura.FechaFin.Value, Importe = 0 });
            await db.SaveChangesAsync();
            var resumen = await repo.ObtenerAsync(ahora);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Existe, Is.True);
                Assert.That(Total, Is.EqualTo(2));
                Assert.That(Items.Single().CodigoPlan, Is.EqualTo("PLAN-2"));
                Assert.That(pagina2.Items.Single().CodigoPlan, Is.EqualTo("PLAN-1"));
                Assert.That(ajena.Items.Single().CodigoPlan, Is.EqualTo("PLAN-3"));
                Assert.That(ausente.Existe, Is.False);
                Assert.That(pagos1.Total, Is.EqualTo(2));
                Assert.That(pagos1.Items.Single().Importe, Is.EqualTo(11));
                Assert.That(pagos1.Items.Single().PeriodoAplicado, Is.False);
                Assert.That(pagos1.Items.Single().RevisionRequerida, Is.True);
                Assert.That(pagos1.Items.Single().CentimosDevueltos, Is.EqualTo(100));
                Assert.That(pagos2.Items.Single().PeriodoAplicado, Is.True);
                Assert.That(pagosAjenos.Items.Single().Importe, Is.EqualTo(12));
                Assert.That(pagosAusentes.Existe, Is.False);
                Assert.That(ordenesPropias.Total, Is.EqualTo(2));
                Assert.That(ordenesPropias.Items.Count(x => x.Voucher != null), Is.EqualTo(2));
                Assert.That(ordenesPropias.Items.Count(x => x.Voucher.Aprobado == false), Is.EqualTo(1));
                Assert.That(resueltos.Total, Is.EqualTo(2));
                Assert.That(resueltos.Items.Single().MotivoResolucion, Is.EqualTo("Revisión 1"));
                Assert.That(rechazados.Items.Single().MotivoResolucion, Is.EqualTo("Revisión 0"));
                Assert.That(aprobados.Items.Single().Aprobado, Is.True);
                Assert.That(ajenos.Items.Single().MotivoResolucion, Is.EqualTo("Revisión 2"));
                Assert.That(resumen.PeriodosAplicadosMes, Is.EqualTo(1));
                Assert.That(resumen.ImportePeriodosAplicadosMes, Is.Zero);
            }

            var periodoOrigen = await db.Set<PeriodoContratado>().SingleAsync(x => x.CodigoPlan == "PLAN-1");
            var periodoMejora = await db.Set<PeriodoContratado>().Include(x => x.OrdenCambioSinCobro).SingleAsync(x => x.CodigoPlan == "PLAN-2");
            var pagoOrigen = await db.Set<PagoVerificado>().Include(x => x.IntentoPago).ThenInclude(x => x.Orden).SingleAsync(x => x.Id == periodoOrigen.PagoVerificadoId);
            pagoOrigen.IntentoPago.Medio = MedioIntentoPago.CargoTokenizado;
            pagoOrigen.IntentoPago.ReferenciaProveedor = pagoOrigen.ReferenciaProveedor;
            periodoMejora.OrdenCambioSinCobro.PeriodoOrigenId = periodoOrigen.Id;
            periodoMejora.OrdenCambioSinCobro.CambioAlFinalizar = false;
            periodoMejora.OrdenCambioSinCobro.CreditoPropuesto = 5;
            await db.SaveChangesAsync();
            var cargoDevuelto = new InvoiceSystemPE.Domain.Interfaces.CargoPasarela(pagoOrigen.ReferenciaProveedor, 1000, 0, "PEN", pagoOrigen.IntentoPago.Orden.IdPublico, true, true, false, 1000);
            var incidencias = new AplicacionPagosRepository(db);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await incidencias.RegistrarIncidenciaAsync(cargoDevuelto, ahora), Is.True);
                Assert.That((await db.Set<PeriodoContratado>().AsNoTracking().SingleAsync(x => x.Id == periodoMejora.Id)).BloqueadoPorPago, Is.True);
                Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(primera.Id, periodoMejora.Id), Is.True);
                Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(segunda.Id, periodoMejora.Id), Is.True);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Una reserva que espera el bloqueo de cuenta observa primero la devolución confirmada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Devolucion_confirmada_impide_reservar_mejora_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var ahora = DateTime.UtcNow;
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid" };
            var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
            var ordenOrigen = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid(), Importe = 39 };
            var intentoOrigen = new IntentoPago { Orden = ordenOrigen, Medio = MedioIntentoPago.CargoTokenizado, Estado = EstadoIntentoPago.Preparado, ReferenciaProveedor = "chr_test_fuente", ExpiraEl = ahora.AddDays(1) };
            var pago = new PagoVerificado { IntentoPago = intentoOrigen, ReferenciaProveedor = "chr_test_fuente", Importe = 39, Moneda = "PEN", VerificadoEl = ahora };
            var suscripcion = new Suscripcion { Cuenta = cuenta, Plan = plan, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-10), FechaFin = ahora.AddDays(20) };
            var origen = new PeriodoContratado { Cuenta = cuenta, Suscripcion = suscripcion, PagoVerificado = pago, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual, Moneda = "PEN", Inicio = suscripcion.FechaInicio, Fin = suscripcion.FechaFin.Value, Importe = 39 };
            db.Add(origen);
            await db.SaveChangesAsync();
            var titular = Guid.NewGuid();
            db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = new Usuario { IdPublico = titular, Correo = "titular@example.invalid", Nombres = "Titular", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true }, EsPropietario = true });
            await db.SaveChangesAsync();
            var mejora = new OrdenContratacion { Cuenta = cuenta, Plan = plan, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = CicloFacturacion.Mensual.ToString(), ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = false, CreditoPropuesto = 10, Importe = 5, PrecioPeriodoPropuesto = plan.PrecioMensual, CotizacionVenceEl = ahora.AddHours(1), CambioAceptadoEl = ahora.AddMinutes(-1), CambioAceptadoPor = titular, MaxEmpresas = plan.MaxEmpresas, MaxUsuarios = plan.MaxUsuarios, MaxComprobantesMes = plan.MaxComprobantesMes, PermiteApi = plan.PermiteApi };
            db.Add(mejora);
            await db.SaveChangesAsync();

            await using (var bloqueador = new AppDbContext(opciones, new EmpresaActual()))
            await using (var intentoContexto = new AppDbContext(opciones, new EmpresaActual()))
            await using (var txTitular = await bloqueador.Database.BeginTransactionAsync())
            {
                await bloqueador.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
                var intento = new IntentoPago { OrdenContratacionId = mejora.Id, AceptadoPor = titular, AceptadoEl = ahora, ExpiraEl = ahora.AddMinutes(30), Estado = EstadoIntentoPago.Preparando };
                var reservaPendiente = new IntentosPagoRepository(intentoContexto).ReservarAsync(cuenta.Id, intento);
                await Task.Delay(150);
                Assert.That(reservaPendiente.IsCompleted, Is.False);
                await bloqueador.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, false));
                await txTitular.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(await reservaPendiente.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.ExisteOtraOrdenPendiente));
                    Assert.That(await db.Set<IntentoPago>().AsNoTracking().AnyAsync(x => x.OrdenContratacionId == mejora.Id), Is.False);
                }
            }
            await db.CuentasUsuarios.Where(x => x.CuentaId == cuenta.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.EsPropietario, true));

            await using var devuelve = new AppDbContext(opciones, new EmpresaActual());
            await using var reserva = new AppDbContext(opciones, new EmpresaActual());
            await using var transaccion = await devuelve.Database.BeginTransactionAsync();
            await devuelve.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuenta.Id}").SingleAsync();
            await devuelve.Set<PagoVerificado>().Where(x => x.Id == pago.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.CentimosDevueltos, 100));
            var intentoNuevo = new IntentoPago { OrdenContratacionId = mejora.Id, AceptadoPor = titular, AceptadoEl = ahora, ExpiraEl = ahora.AddMinutes(30), Estado = EstadoIntentoPago.Preparando };
            var pendiente = new IntentosPagoRepository(reserva).ReservarAsync(cuenta.Id, intentoNuevo);
            await Task.Delay(150);
            Assert.That(pendiente.IsCompleted, Is.False);
            await transaccion.CommitAsync();
            var resultado = await pendiente.WaitAsync(TimeSpan.FromSeconds(20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultado, Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.ExisteOtraOrdenPendiente));
                Assert.That(await db.Set<IntentoPago>().AsNoTracking().AnyAsync(x => x.OrdenContratacionId == mejora.Id), Is.False);
            }

            var operador = new Usuario { Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "ficticio", Activo = true, MfaHabilitado = true };
            var banco = new EntidadFinanciera { Codigo = "BANCO-PRUEBA", Nombre = "Banco de prueba", Activa = true };
            mejora.InicioPropuesto = ahora;
            mejora.FinPropuesto = origen.Fin;
            var voucher = new VoucherTransferencia { DestinoTransferencia = new DestinoTransferencia { EntidadFinanciera = banco, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" }, Cuenta = cuenta, Orden = mejora, Ruta = "transferencias/prueba", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = titular };
            db.AddRange(operador, banco, voucher);
            db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { Usuario = operador, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosResolver });
            await db.SaveChangesAsync();
            await using (var revision = new AppDbContext(opciones, new EmpresaActual()))
            {
                var resultadoVoucher = await new VouchersTransferenciaRepository(revision, null).ResolverAsync(voucher.IdPublico, operador.IdPublico, true, "Abono confirmado", banco.Id, new string('B', 64), mejora.Importe, DateTime.UtcNow);
                Assert.That(resultadoVoucher, Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoResolucionVoucher.Conflicto));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<VoucherTransferencia>().AsNoTracking().SingleAsync(x => x.Id == voucher.Id)).PendienteRevision, Is.True);
                Assert.That(await db.Set<PeriodoContratado>().AsNoTracking().CountAsync(x => x.CuentaId == cuenta.Id), Is.EqualTo(1));
            }
            db.Remove(voucher);
            await db.SaveChangesAsync();

            // En la base aislada, quitar la devolución demuestra que la misma orden cumple los demás requisitos.
            await db.Set<PagoVerificado>().Where(x => x.Id == pago.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.CentimosDevueltos, 0));
            await using var control = new AppDbContext(opciones, new EmpresaActual());
            var nuevoIntento = new IntentoPago { OrdenContratacionId = mejora.Id, AceptadoPor = titular, AceptadoEl = ahora, ExpiraEl = ahora.AddMinutes(30), Estado = EstadoIntentoPago.Preparando };
            Assert.That(await new IntentosPagoRepository(control).ReservarAsync(cuenta.Id, nuevoIntento), Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoReservaPago.Creada));

            // La eliminación siguiente afecta únicamente a la base temporal de la prueba.
            await db.Set<IntentoPago>().Where(x => x.OrdenContratacionId == mejora.Id).ExecuteDeleteAsync();
            var nuevoVoucher = new VoucherTransferencia { DestinoTransferencia = new DestinoTransferencia { EntidadFinanciera = banco, Entidad = "Banco de prueba", Titular = "Titular", Moneda = "PEN", NumeroCuenta = "123456789" }, Cuenta = cuenta, Orden = mejora, Ruta = "transferencias/otra-prueba", HashSha256 = new string('C', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = titular };
            db.Add(nuevoVoucher);
            await db.SaveChangesAsync();
            await using var revisionSinDevolucion = new AppDbContext(opciones, new EmpresaActual());
            var aprobado = await new VouchersTransferenciaRepository(revisionSinDevolucion, null).ResolverAsync(nuevoVoucher.IdPublico, operador.IdPublico, true, "Abono confirmado", banco.Id, new string('D', 64), mejora.Importe, DateTime.UtcNow);
            Assert.That(aprobado, Is.EqualTo(InvoiceSystemPE.Domain.Interfaces.ResultadoResolucionVoucher.Resuelto));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}