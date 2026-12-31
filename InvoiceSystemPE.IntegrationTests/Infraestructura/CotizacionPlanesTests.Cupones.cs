using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Cupones y promociones.</summary>
public sealed partial class CotizacionPlanesTests
{
    /// <summary>Un voucher rechazado permite liberar el cupón sin eliminar la evidencia.</summary>
    [Test]
    public async Task Voucher_rechazado_permite_liberar_cupon_y_recuperar_cupo()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var solicitud = new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid());
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, solicitud);
        Assert.That(reservada.Status, Is.True);
        var datos = reservada.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), ordenes, new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var voucher = await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That((await ordenes.LiberarCuponAsync(1, propietario, datos.Orden.IdPublico)).Status, Is.False);
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, new SolicitudResolucionVoucher(false, "No se encontró el abono", null, null, null))).Status, Is.True);
            Assert.That((await ordenes.LiberarCuponAsync(1, propietario, datos.Orden.IdPublico)).Status, Is.True);
            Assert.That((await ordenes.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() })).Status, Is.True);
            Assert.That(await db.Set<VoucherTransferencia>().CountAsync(), Is.EqualTo(1));
            Assert.That(almacenamiento.Archivos, Has.Count.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.liberar"), Is.EqualTo(1));
        }
    }

    /// <summary>Una renovación totalmente cubierta se programa una sola vez sin registrar un pago.</summary>
    [Test]
    public async Task Renovacion_totalmente_promocional_se_programa_sin_cobro()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var inicial = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "GRATIS", 39, 39, Guid.NewGuid()));
        var datos = inicial.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Status, Is.True);
        var renovacion = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 0, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacion.Status, Is.True);
            Assert.That(renovacion.Value.DescuentoPromocional, Is.EqualTo(39));
            Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Value.IdPublico)).Status, Is.False);
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, renovacion.Value.IdPublico, new SolicitudAceptacionCambio(true, renovacion.Value))).Status, Is.True);
        }
        Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Value.IdPublico)).Status, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Value.IdPublico)).Status, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.renovacion.sin-cobro"), Is.EqualTo(1));
        }
    }

    /// <summary>Un cupón que cubre el período completo se confirma sin inventar un pago.</summary>
    [Test]
    public async Task Cupon_total_activa_periodo_sin_pago_y_es_idempotente()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "GRATIS", 39, 39, Guid.NewGuid()));
        Assert.That(reservada.Status, Is.True);
        var datos = reservada.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, false, condiciones)).Status, Is.False);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones with { Importe = 1 })).Status, Is.False);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, Guid.NewGuid(), datos.Orden.IdPublico, true, condiciones)).Status, Is.False);
        }
        var fueraDeVigencia = await new AplicacionPagosRepository(db).AplicarCuponSinCobroAsync(1, datos.Orden.IdPublico, propietario, datos.ReservaVenceEl.Value.AddSeconds(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fueraDeVigencia, Is.Null);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Status, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).ValorParaCredito, Is.Zero);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
        }

        var cotizaciones = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
        var cotizacion = await cotizaciones.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true));
        Assert.That(cotizacion.Status, Is.True);
        var renovacion = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, cotizacion.Value.ImporteReferencial, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacion.Status, Is.True);
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, renovacion.Value.IdPublico, new SolicitudAceptacionCambio(true, renovacion.Value))).Status, Is.True);
        }
        var checkout = CrearCheckout(db, new PasarelaFalsa());
        Assert.That((await checkout.PrepararAsync(1, propietario, renovacion.Value.IdPublico, Confirmar(renovacion.Value))).Status, Is.True);
        var pago = await checkout.VerificarPagoAsync(1, propietario, renovacion.Value.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pago.Status, Is.True);
            Assert.That(pago.Value.PendienteAplicacion, Is.False);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync(x => x.PagoVerificadoId != null)).Importe, Is.EqualTo(39));
        }
        var periodoInicial = await db.Set<PeriodoContratado>().SingleAsync(x => x.OrdenCambioSinCobroId != null);
        var periodoRenovado = await db.Set<PeriodoContratado>().SingleAsync(x => x.PagoVerificadoId != null);
        var historial = new CuponesRepository(db);
        var promocionInicial = await historial.ObtenerPromocionPeriodoAsync(1, periodoInicial.Id);
        var promocionRenovada = await historial.ObtenerPromocionPeriodoAsync(1, periodoRenovado.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(promocionInicial, Is.Not.Null);
            Assert.That(promocionRenovada, Is.EqualTo(promocionInicial));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(promocionRenovada.InicioUtc, Is.EqualTo(periodoInicial.Inicio));
            Assert.That(await historial.ObtenerPromocionPeriodoAsync(2, periodoRenovado.Id), Is.Null);
        }
    }

    /// <summary>Una transferencia con cupón se aplica únicamente tras revisión independiente del importe.</summary>
    [Test]
    public async Task Voucher_con_cupon_solo_redime_al_aprobar_importe_correcto()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        db.Set<EntidadFinanciera>().Add(new EntidadFinanciera { Codigo = "BANCO1", Nombre = "Entidad de prueba" });
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var reservada = await CrearServicioOrdenes(db).CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Status, Is.True);
        var datos = reservada.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        byte[] imagen = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        Assert.That((await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } }, imagen)).Status, Is.False);
        var voucher = await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Reservada));
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        var solicitud = new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud with { ImporteConfirmado = 39m })).Status, Is.False);
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud)).Status, Is.False);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).ValorParaCredito, Is.EqualTo(35.10m));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).PrecioReferenciaCiclo, Is.EqualTo(39m));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
        }
    }

    /// <summary>Un cupón se aplica solo después de confirmar el pago al proveedor.</summary>
    [Test]
    public async Task Checkout_con_cupon_confirma_pago_y_redime_una_vez()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Status, Is.True);
        var datos = reservada.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var pasarela = new PasarelaFalsa { EstadoConsulta = "pending" };
        var checkout = CrearCheckout(db, pasarela);
        var alterada = new SolicitudCheckout("+51999999999", true, condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } });
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, alterada)).Status, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, new SolicitudCheckout("+51999999999", true, condiciones))).Status, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico)).Status, Is.False);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Reservada));
        }
        pasarela.EstadoConsulta = "paid";

        var pago = await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico);
        var repetido = await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pago.Status, Is.True);
            Assert.That(pago.Value.Importe, Is.EqualTo(35.10m));
            Assert.That(pago.Value.PendienteAplicacion, Is.False);
            Assert.That(repetido.Value.IdPublico, Is.EqualTo(pago.Value.IdPublico));
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).ValorParaCredito, Is.EqualTo(35.10m));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).PrecioReferenciaCiclo, Is.EqualTo(39m));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
        }
        var historial = await ordenes.ListarAsync(1, propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(historial.Value.Items.Single().EstadoCupon, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(historial.Value.Items.Single().Cupon, Is.EqualTo(condiciones.Cupon));
        }
    }

    /// <summary>El cargo tokenizado exige el desglose del cupón y aplica el descuento una sola vez.</summary>
    [Test]
    public async Task Cargo_tokenizado_con_cupon_valida_condiciones_y_redime_una_vez()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var reservada = await CrearServicioOrdenes(db).CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Status, Is.True);
        var datos = reservada.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var pasarela = new PasarelaCargosFalsa();
        var servicio = CrearCargos(db, pasarela);
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } } };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud)).Status, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
        }
        solicitud.Condiciones = condiciones;

        var primero = await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Status, Is.True);
            Assert.That(primero.Value.Pago.Importe, Is.EqualTo(35.10m));
            Assert.That(primero.Value.Pago.PendienteAplicacion, Is.False);
            Assert.That(repetido.Value.Pago.IdPublico, Is.EqualTo(primero.Value.Pago.IdPublico));
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
        }
    }

    /// <summary>La reserva consume un cupo una sola vez y exige el desglose antes de cobrar.</summary>
    [Test]
    public async Task Reserva_de_cupon_es_idempotente_y_no_inicia_cobro()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var repo = new CuponesRepository(db);
        var administracion = new CuponesService(repo, new UsuariosRepository(db), TimeProvider.System);
        var cupon = new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico);
        Assert.That((await administracion.CrearAsync(propietario, cupon)).Status, Is.True);
        var servicio = CrearServicioOrdenes(db);
        var solicitud = new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39m, 3.90m, Guid.NewGuid());

        var primera = await servicio.CrearConCuponAsync(1, propietario, solicitud);
        var repetida = await servicio.CrearConCuponAsync(1, propietario, solicitud);
        var sinCupo = await servicio.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() });
        var distinta = await servicio.CrearConCuponAsync(1, propietario, solicitud with { DescuentoEsperado = 1 });
        var ajena = await servicio.CrearConCuponAsync(1, Guid.NewGuid(), solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(primera.Value.Orden.Importe, Is.EqualTo(35.10m));
            Assert.That(repetida.Value.Orden.IdPublico, Is.EqualTo(primera.Value.Orden.IdPublico));
            Assert.That(sinCupo.Status, Is.False);
            Assert.That(distinta.Status, Is.False);
            Assert.That(ajena.Status, Is.False);
            Assert.That(await db.Set<RedencionCupon>().CountAsync(), Is.EqualTo(1));
        }
        var normal = await servicio.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 35.10m, solicitud.ClaveIdempotencia));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(normal.Status, Is.False);
            Assert.That((await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Value.Orden.IdPublico, Confirmar(primera.Value.Orden))).Status, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
            Assert.That((await servicio.LiberarCuponAsync(1, Guid.NewGuid(), primera.Value.Orden.IdPublico)).Status, Is.False);
            Assert.That((await servicio.LiberarCuponAsync(1, propietario, primera.Value.Orden.IdPublico)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.LiberarCuponAsync(1, propietario, primera.Value.Orden.IdPublico)).Status, Is.True);
            Assert.That((await servicio.CrearConCuponAsync(1, propietario, solicitud)).Status, Is.False);
            Assert.That((await servicio.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() })).Status, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.liberar"), Is.EqualTo(1));
        }
        var pendiente = await db.Set<RedencionCupon>().SingleAsync(x => x.Estado == EstadoRedencionCupon.Reservada);
        var ordenPendiente = await db.Set<OrdenContratacion>().SingleAsync(x => x.Id == pendiente.OrdenId);
        db.Set<IntentoPago>().Add(new IntentoPago { OrdenContratacionId = ordenPendiente.Id, Estado = EstadoIntentoPago.ResultadoDesconocido, ExpiraEl = DateTime.UtcNow.AddMinutes(1) });
        await db.SaveChangesAsync();
        Assert.That((await servicio.LiberarCuponAsync(1, propietario, ordenPendiente.IdPublico)).Status, Is.False);
    }

    /// <summary>La cotización de cupón es referencial, respeta la cuenta y no consume cupos.</summary>
    [Test]
    public async Task Cotizacion_de_cupon_respeta_destino_vigencia_y_reservas()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var ahora = DateTime.UtcNow;
        var reloj = new RelojFijo(new DateTimeOffset(ahora));
        var repo = new CuponesRepository(db);
        var administracion = new CuponesService(repo, new UsuariosRepository(db), reloj);
        var solicitud = new SolicitudCuponPromocional("PROMO10", 10, ahora.AddMinutes(-1), ahora.AddDays(1), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico);
        Assert.That((await administracion.CrearAsync(propietario, solicitud)).Status, Is.True);
        var servicio = new CotizacionCuponService(CrearServicio(db), new SeguridadRepository(db), repo, reloj);
        var entrada = new SolicitudCotizacionCupon("BASICO", CicloFacturacion.Mensual, "promo10");

        var resultado = await servicio.ConsultarAsync(1, propietario, entrada);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.Descuento, Is.EqualTo(3.90m));
            Assert.That(resultado.Value.Total, Is.EqualTo(35.10m));
            Assert.That(resultado.Value.EsReferencial, Is.True);
            Assert.That((await servicio.ConsultarAsync(1, Guid.NewGuid(), entrada)).Status, Is.False);
            Assert.That((await servicio.ConsultarAsync(1, propietario, entrada with { CodigoCupon = "NO-EXISTE" })).Status, Is.False);
            Assert.That(await db.Set<RedencionCupon>().CountAsync(), Is.Zero);
        }

        var parcial = solicitud with { Codigo = "PARCIAL", DuracionMeses = null, DuracionDias = 15, MaxUsos = null };
        Assert.That((await administracion.CrearAsync(propietario, parcial)).Status, Is.True);
        var simulacionParcial = await servicio.ConsultarAsync(1, propietario, entrada with { CodigoCupon = "PARCIAL" });
        var descuentoEsperado = decimal.Round(39m * 0.10m * 15m / (decimal)(ahora.AddMonths(1) - ahora).TotalDays, 2, MidpointRounding.AwayFromZero);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(simulacionParcial.Value.Descuento, Is.EqualTo(descuentoEsperado));
            Assert.That(simulacionParcial.Value.FinCoberturaReferencial, Is.EqualTo(ahora.AddDays(15)));
        }

        var cupon = await db.Set<CuponPromocional>().SingleAsync(x => x.Codigo == "PROMO10");
        var reserva = new RedencionCupon { CuponId = cupon.Id, CuentaId = 1, OrdenId = 123, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = ahora.AddMinutes(-1), Porcentaje = 10, Descuento = 3.90m };
        db.Set<RedencionCupon>().Add(reserva);
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, entrada)).Status, Is.False);
        reserva.Estado = EstadoRedencionCupon.Liberada;
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, entrada)).Status, Is.True);
    }

    /// <summary>La configuración de cupones exige operador habilitado y no altera precios ni suscripciones.</summary>
    [Test]
    public async Task Cupon_se_configura_y_desactiva_sin_aplicar_descuento()
    {
        await using var db = CrearContexto();
        var operadorId = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var servicio = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        var cuenta = await db.Cuentas.SingleAsync();
        var solicitud = new SolicitudCuponPromocional("  BIENVENIDA-10 ", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddDays(10), null, 2, 5, "BASICO", cuenta.IdPublico);
        Assert.That((await servicio.CrearAsync(operadorId, solicitud)).Status, Is.False);
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.CrearAsync(operadorId, solicitud with { DuracionDias = 10 })).Status, Is.False);
            Assert.That((await servicio.CrearAsync(operadorId, solicitud with { CodigoPlan = "PRUEBA" })).Status, Is.False);
        }

        var creado = await servicio.CrearAsync(operadorId, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(creado.Status, Is.True);
            Assert.That(creado.Value.Codigo, Is.EqualTo("BIENVENIDA-10"));
            Assert.That((await servicio.CrearAsync(operadorId, solicitud)).Status, Is.False);
            Assert.That((await CrearServicio(db).ConsultarAsync(1, operadorId, new SolicitudCotizacionPlan("BASICO", CicloFacturacion.Mensual))).Value.ImporteReferencial, Is.EqualTo(39));
            Assert.That((await servicio.DesactivarAsync(operadorId, creado.Value.IdPublico)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.DesactivarAsync(operadorId, creado.Value.IdPublico)).Status, Is.True);
            Assert.That((await servicio.ListarAsync()).Value.Single().Activo, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.cupones.crear"), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.cupones.desactivar"), Is.EqualTo(1));
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>La vigencia original limita descuentos en períodos posteriores, con prorrateo por tiempo real.</summary>
    [Test]
    public void Descuento_en_periodos_posteriores_respeta_vigencia_original()
    {
        var inicio = new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Utc);
        var segundo = inicio.AddMonths(1);
        var tercero = inicio.AddMonths(2);
        var cuarto = inicio.AddMonths(3);
        var (descuento, finCobertura) = CalculoDescuentoCupon.CalcularPeriodo(10, null, 2, 39, inicio, segundo, tercero);
        var (vencidoDescuento, _) = CalculoDescuentoCupon.CalcularPeriodo(10, null, 2, 39, inicio, tercero, cuarto);
        var (parcialDescuento, _) = CalculoDescuentoCupon.CalcularPeriodo(10, 45, null, 39, inicio, segundo, tercero);
        var (perpetuoDescuento, _) = CalculoDescuentoCupon.CalcularPeriodo(10, null, null, 39, inicio, tercero, cuarto);
        var (antesDescuento, _) = CalculoDescuentoCupon.CalcularPeriodo(10, null, 2, 39, inicio, inicio.AddMonths(-2), inicio.AddMonths(-1));
        var (parcialInicialDescuento, _) = CalculoDescuentoCupon.CalcularPeriodo(10, null, 2, 39, inicio, inicio.AddDays(-10), inicio.AddDays(10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(descuento, Is.EqualTo(3.90m));
            Assert.That(finCobertura, Is.EqualTo(tercero));
            Assert.That(vencidoDescuento, Is.Zero);
            Assert.That(parcialDescuento, Is.EqualTo(decimal.Round(3.90m * (decimal)(inicio.AddDays(45) - segundo).Ticks / (tercero - segundo).Ticks, 2, MidpointRounding.AwayFromZero)));
            Assert.That(perpetuoDescuento, Is.EqualTo(3.90m));
            Assert.That(antesDescuento, Is.Zero);
            Assert.That(parcialInicialDescuento, Is.EqualTo(1.95m));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => CalculoDescuentoCupon.CalcularPeriodo(10, 1, 1, 39, inicio, segundo, tercero));
    }

    /// <summary>La vista previa de renovación conserva la vigencia original y no altera el plan.</summary>
    [TestCase("checkout")]
    [TestCase("cargo")]
    [TestCase("voucher")]
    public async Task Renovacion_promocional_simula_descuento_del_segundo_mes(string medio)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 1, Codigo = PermisosPlataforma.PagosConfigurar });
        db.Usuarios.Local.Single().MfaHabilitado = true;
        db.Set<EntidadFinanciera>().Add(new EntidadFinanciera { Codigo = "BANCO1", Nombre = "Entidad de prueba" });
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var cupones = new CuponesService(new CuponesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("TRESMESES", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Status, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reserva = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "TRESMESES", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reserva.Status, Is.True);
        var datos = reserva.Value;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var checkout = CrearCheckout(db, new PasarelaFalsa());
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, new SolicitudCheckout("+51999999999", true, condiciones))).Status, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico)).Status, Is.True);
        }
        var cambios = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
        var simulador = new CotizacionRenovacionPromocionalService(cambios, new SeguridadRepository(db), new SuscripcionesRepository(db), new CuponesRepository(db));
        var solicitud = new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true);

        var resultado = await simulador.ConsultarAsync(1, propietario, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.Descuento, Is.EqualTo(3.90m));
            Assert.That(resultado.Value.Total, Is.EqualTo(35.10m));
        }
        var cotizacion = await cambios.ConsultarAsync(1, propietario, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cotizacion.Value.DescuentoPromocional, Is.EqualTo(3.90m));
            Assert.That(cotizacion.Value.CreditoNoConsumido, Is.Zero);
            Assert.That(cotizacion.Value.ImporteReferencial, Is.EqualTo(35.10m));
            Assert.That((await simulador.ConsultarAsync(1, Guid.NewGuid(), solicitud)).Status, Is.False);
            Assert.That((await simulador.ConsultarAsync(1, propietario, solicitud with { Ciclo = CicloFacturacion.Anual })).Status, Is.False);
        }
        var ordenPrecioCompleto = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 39, Guid.NewGuid()));
        Assert.That(ordenPrecioCompleto.Status, Is.False);
        var ordenPromocional = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 35.10m, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordenPromocional.Status, Is.True);
            Assert.That(ordenPromocional.Value.DescuentoPromocional, Is.EqualTo(3.90m));
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, ordenPromocional.Value.IdPublico, new SolicitudAceptacionCambio(true, ordenPromocional.Value))).Status, Is.True);
        }
        if (medio == "checkout")
        {
            var checkoutRenovacion = CrearCheckout(db, new PasarelaFalsa { Referencia = "ord_test_renovacion" });
            Assert.That((await checkoutRenovacion.PrepararAsync(1, propietario, ordenPromocional.Value.IdPublico, Confirmar(ordenPromocional.Value))).Status, Is.True);
            var pagoRenovacion = await checkoutRenovacion.VerificarPagoAsync(1, propietario, ordenPromocional.Value.IdPublico);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pagoRenovacion.Status, Is.True);
                Assert.That(pagoRenovacion.Value.PendienteAplicacion, Is.False);
            }
        }
        else if (medio == "cargo")
        {
            var cargo = await CrearCargos(db, new PasarelaCargosFalsa()).CrearAsync(1, propietario, ordenPromocional.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(ordenPromocional.Value).Condiciones });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cargo.Status, Is.True);
                Assert.That(cargo.Value.Pago.PendienteAplicacion, Is.False);
            }
        }
        else
        {
            var almacenamiento = new AlmacenVouchersFalso();
            var repo = new VouchersTransferenciaRepository(db, almacenamiento);
            var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), ordenes, new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            var voucher = await recepcion.RegistrarAsync(1, propietario, ordenPromocional.Value.IdPublico, DestinoPrueba, true, Confirmar(ordenPromocional.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
            Assert.That(voucher.Status, Is.True);
            var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
            var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m))).Status, Is.True);
        }
        Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
        var nuevoPeriodo = await db.Set<PeriodoContratado>().OrderByDescending(x => x.Inicio).FirstAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nuevoPeriodo.ValorParaCredito, Is.EqualTo(35.10m));
            Assert.That(nuevoPeriodo.PrecioReferenciaCiclo, Is.EqualTo(39m));
        }
    }
}