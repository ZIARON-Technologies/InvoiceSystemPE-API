using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Destinos de transferencia y revisión de vouchers.</summary>
public sealed partial class CotizacionPlanesTests
{
    /// <summary>Los destinos se crean y desactivan con permiso de plataforma y auditoría.</summary>
    [Test]
    public async Task Destinos_de_transferencia_exigen_operador_autorizado_y_conservan_historial()
    {
        await using var db = CrearContexto();
        var operador = PrepararDatos(db);
        db.Set<DestinoTransferencia>().RemoveRange(db.Set<DestinoTransferencia>().Local);
        var usuario = db.Usuarios.Local.Single();
        usuario.MfaHabilitado = true;
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { Usuario = usuario, Codigo = InvoiceSystemPE.Common.Seguridad.PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var repo = new DestinosTransferenciaRepository(db, new ClienteSinSolicitud());
        var servicio = new DestinosTransferenciaService(repo, new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), new UsuariosRepository(db), new PermisosPlataformaRepository(db), new AuditoriaFalsa(), TimeProvider.System);
        var datos = new SolicitudDestinoTransferencia("BANCO-DESTINO", "Empresa de prueba", "PEN", "123456789", "12345678901234567890");
        var creado = await servicio.CrearAsync(operador, datos);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creado.Status, Is.True, creado.Message);
            Assert.That((await servicio.ListarAsync(operador)).Value, Has.Count.EqualTo(1));
            Assert.That((await servicio.DesactivarAsync(operador, creado.Value.IdPublico)).Status, Is.True);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.DesactivarAsync(operador, creado.Value.IdPublico)).Status, Is.False);
            Assert.That((await repo.ListarAsync(false)), Is.Empty);
            Assert.That((await repo.ListarAsync(true)).Single().Activo, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.EntidadId == creado.Value.IdPublico.ToString()), Is.EqualTo(2));
            Assert.That(await db.Auditorias.AnyAsync(x => x.Detalle != null && x.Detalle.Contains(datos.NumeroCuenta)), Is.False);
            Assert.That((await servicio.CrearAsync(Guid.NewGuid(), datos)).Status, Is.False);
        }
    }

    /// <summary>El titular consulta destinos configurados sin registrar ni aprobar pagos.</summary>
    [Test]
    public async Task Informacion_de_transferencia_solo_muestra_destinos_validos_al_titular()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var opciones = new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 100, MaxBytesSolicitudVoucher = 200 };
        var configurado = db.Set<DestinoTransferencia>().Local.Single();
        configurado.Titular = "Empresa de prueba";
        configurado.Cci = "12345678901234567890";
        await db.SaveChangesAsync();
        var destinos = new DestinosTransferenciaRepository(db, new ClienteSinSolicitud());
        var servicio = new InformacionTransferenciaService(new EmpresasRepository(db), destinos, opciones, new AnalizadorFalso());
        var resultado = await servicio.ObtenerAsync(1, propietario);
        var ajeno = await servicio.ObtenerAsync(1, Guid.NewGuid());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.Configurada, Is.True);
            Assert.That(resultado.Value.Cuentas.Single().Moneda, Is.EqualTo("PEN"));
            Assert.That(ajeno.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Forbidden));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        var medios = new DisponibilidadPagosService(servicio, new PasarelaFalsa(), new PasarelaCargosFalsa(), new OpcionesCheckout { MinutosVigencia = 30 });
        var disponibles = await medios.ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(disponibles.Status, Is.True);
            Assert.That(disponibles.Value.CheckoutPruebaConfigurado, Is.True);
            Assert.That(disponibles.Value.CargoPruebaConfigurado, Is.True);
            Assert.That(disponibles.Value.TransferenciaConfigurada, Is.True);
            Assert.That((await medios.ObtenerAsync(1, Guid.NewGuid())).Status, Is.False);
        }
        var sinVigencia = await new DisponibilidadPagosService(servicio, new PasarelaFalsa(), new PasarelaCargosFalsa(), new OpcionesCheckout()).ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinVigencia.Value.CheckoutPruebaConfigurado, Is.False);
            Assert.That(sinVigencia.Value.CargoPruebaConfigurado, Is.False);
        }
        var sinAnalizador = await new InformacionTransferenciaService(new EmpresasRepository(db), destinos, opciones, new AnalizadorFalso(ResultadoAnalisisArchivo.NoDisponible)).ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinAnalizador.Value.Configurada, Is.False);
            Assert.That(sinAnalizador.Value.Cuentas, Is.Empty);
        }
        opciones.Habilitado = false;
        var deshabilitada = await servicio.ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(deshabilitada.Value.Configurada, Is.False);
            Assert.That(deshabilitada.Value.Cuentas, Is.Empty);
        }
    }

    /// <summary>Un análisis fallido o con detección no guarda el voucher.</summary>
    [TestCase(ResultadoAnalisisArchivo.AmenazaDetectada)]
    [TestCase(ResultadoAnalisisArchivo.NoDisponible)]
    public async Task Voucher_requiere_un_analisis_exitoso(ResultadoAnalisisArchivo resultadoAnalisis)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var almacenamiento = new AlmacenVouchersFalso();
        var servicio = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new VouchersTransferenciaRepository(db, almacenamiento), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(resultadoAnalisis), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);

        var resultado = await servicio.RegistrarAsync(1, propietario, orden.Value.IdPublico, DestinoPrueba, true, Confirmar(orden.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(await db.Set<VoucherTransferencia>().CountAsync(), Is.Zero);
            Assert.That(almacenamiento.Archivos, Is.Empty);
        }
    }

    /// <summary>El voucher se conserva privado y no activa el plan ni permite preparar otro pago pendiente.</summary>
    [Test]
    public async Task Voucher_requiere_propietario_aceptacion_y_no_activa_plan()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var servicioOrdenes = CrearServicioOrdenes(db);
        var primera = await servicioOrdenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var segunda = await servicioOrdenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var almacenamiento = new AlmacenVouchersFalso();
        var servicio = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new VouchersTransferenciaRepository(db, almacenamiento), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var condiciones = Confirmar(primera.Value).Condiciones;
        byte[] imagen = [137, 80, 78, 71, 13, 10, 26, 10, 1];

        var ajeno = await servicio.RegistrarAsync(1, Guid.NewGuid(), primera.Value.IdPublico, DestinoPrueba, true, condiciones, imagen);
        var sinAceptar = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, false, condiciones, imagen);
        var invalido = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, true, condiciones, [1, 2, 3]);
        var sinDestino = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, Guid.Empty, true, condiciones, imagen);
        var destinoDesconocido = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, Guid.NewGuid(), true, condiciones, imagen);
        var primero = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, true, condiciones, imagen);
        (await db.Set<DestinoTransferencia>().SingleAsync()).Activo = false;
        await db.SaveChangesAsync();
        var repetido = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, true, condiciones, imagen);
        var destinoDistinto = await servicio.RegistrarAsync(1, propietario, primera.Value.IdPublico, Guid.NewGuid(), true, condiciones, imagen);
        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, segunda.Value.IdPublico, Confirmar(segunda.Value));
        var auditoria = new AuditoriaFalsa();
        var revision = new RevisionVouchersService(new VouchersTransferenciaRepository(db, almacenamiento), new UsuariosRepository(db), almacenamiento, auditoria, new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var listadoSinMfa = await revision.ListarAsync(propietario, 1, 20);
        var descargaSinMfa = await revision.DescargarAsync(propietario, primero.Value.IdPublico);
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        var listado = await revision.ListarAsync(propietario, 1, 20);
        var archivo = await revision.DescargarAsync(propietario, primero.Value.IdPublico);
        almacenamiento.Archivos[almacenamiento.Archivos.Keys.Single()] = [0, 1, 2];
        var alterado = await revision.DescargarAsync(propietario, primero.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Status, Is.False);
            Assert.That(sinAceptar.Status, Is.False);
            Assert.That(invalido.Status, Is.False);
            Assert.That(sinDestino.Status, Is.False);
            Assert.That(destinoDesconocido.Status, Is.False);
            Assert.That(primero.Status, Is.True);
            Assert.That(primero.Value.PendienteRevision, Is.True);
            Assert.That(primero.Value.DestinoId, Is.EqualTo(DestinoPrueba));
            Assert.That(repetido.Value.IdPublico, Is.EqualTo(primero.Value.IdPublico));
            Assert.That(destinoDistinto.Status, Is.False);
            Assert.That(almacenamiento.Archivos, Has.Count.EqualTo(1));
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(checkout.Status, Is.False);
            Assert.That(listadoSinMfa.Status, Is.False);
            Assert.That(descargaSinMfa.Status, Is.False);
            Assert.That(listado.Value.Total, Is.EqualTo(1));
            Assert.That(listado.Value.Items.Single().Destino.IdPublico, Is.EqualTo(DestinoPrueba));
            Assert.That(archivo.Value.TipoContenido, Is.EqualTo("application/octet-stream"));
            Assert.That(archivo.Value.Contenido, Is.EqualTo(imagen));
            Assert.That(alterado.Status, Is.False);
            Assert.That(auditoria.Registros, Has.Count.EqualTo(2));
        }
    }

    /// <summary>Una transferencia ya realizada puede reportarse si su destino fue desactivado.</summary>
    [Test]
    public async Task Voucher_admite_destino_historico_sin_aprobar_el_pago()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        (await db.Set<DestinoTransferencia>().SingleAsync()).Activo = false;
        await db.SaveChangesAsync();
        var almacenamiento = new AlmacenVouchersFalso();
        var servicio = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new VouchersTransferenciaRepository(db, almacenamiento), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var resultado = await servicio.RegistrarAsync(1, propietario, orden.Value.IdPublico, DestinoPrueba, true, Confirmar(orden.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True, resultado.Message);
            Assert.That(resultado.Value.PendienteRevision, Is.True);
            Assert.That(resultado.Value.DestinoActivo, Is.False);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una transferencia de cambio exige aceptación y revisión independiente antes de programarse.</summary>
    [Test]
    public async Task Voucher_de_cambio_programa_solo_al_ser_aprobado()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<EntidadFinanciera>().Add(new EntidadFinanciera { Codigo = "BANCO1", Nombre = "Entidad de prueba" });
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var actual = await db.Suscripciones.SingleAsync();
        var inicio = DateTime.UtcNow.AddDays(-10);
        var fin = inicio.AddDays(30);
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var orden = await servicio.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Anual, true, 390, Guid.NewGuid()));
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), servicio, new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        byte[] imagen = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        var noAceptado = await recepcion.RegistrarAsync(1, propietario, orden.Value.IdPublico, DestinoPrueba, true, Confirmar(orden.Value).Condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(noAceptado.Status, Is.False);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Value.IdPublico, new SolicitudAceptacionCambio(true, orden.Value))).Status, Is.True);
        }
        var voucher = await recepcion.RegistrarAsync(1, propietario, orden.Value.IdPublico, DestinoPrueba, true, Confirmar(orden.Value).Condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;

        var aprobado = await revision.ResolverAsync(operador, voucher.Value.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(aprobado.Status, Is.True);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync(x => x.VoucherTransferenciaId != null)).Inicio, Is.EqualTo(fin));
            Assert.That((await revision.ResolverAsync(operador, voucher.Value.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m))).Status, Is.False);
        }
    }

    /// <summary>Solo una revisión independiente por el importe exacto activa un único período.</summary>
    [Test]
    public async Task Aprobacion_de_voucher_registra_decision_y_activa_plan_una_sola_vez()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Set<EntidadFinanciera>().Add(new EntidadFinanciera { Codigo = "BANCO1", Nombre = "Entidad de prueba" });
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var voucher = await recepcion.RegistrarAsync(1, propietario, orden.Value.IdPublico, DestinoPrueba, true, Confirmar(orden.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var solicitud = new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 39m);

        var entidadInexistente = await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud with { EntidadBancaria = "NO-EXISTE" });
        var entidadDistinta = await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud with { EntidadBancaria = "BANCO1" });
        var bancoDistinto = await db.Set<EntidadFinanciera>().SingleAsync(x => x.Codigo == "BANCO1");
        var rechazoDirecto = await repo.ResolverAsync(voucher.Value.IdPublico, operador, true, "Abono confirmado", bancoDistinto.Id, new string('A', 64), 39m, DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(entidadDistinta.Status, Is.False);
            Assert.That(rechazoDirecto, Is.EqualTo(ResultadoResolucionVoucher.Conflicto));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That((await repo.ObtenerPendienteAsync(voucher.Value.IdPublico)), Is.Not.Null);
        }
        var importeErrado = await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud with { ImporteConfirmado = 10m });
        var aprobado = await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud);
        var repetido = await revision.ResolverAsync(operador, voucher.Value.IdPublico, solicitud);
        var estado = await recepcion.ObtenerAsync(1, propietario, orden.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(importeErrado.Status, Is.False);
            Assert.That(entidadInexistente.Status, Is.False);
            Assert.That(aprobado.Status, Is.True);
            Assert.That(repetido.Status, Is.False);
            Assert.That(estado.Value.Aprobado, Is.True);
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).VoucherTransferenciaId, Is.Not.Null);
            Assert.That(await db.Suscripciones.CountAsync(x => x.Estado == EstadoSuscripcion.Activa), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.vouchers.aprobar"), Is.EqualTo(1));
        }
    }

    /// <summary>El rechazo conserva la evidencia y permite presentar una nueva orden sin activar el plan.</summary>
    [Test]
    public async Task Rechazo_de_voucher_no_crea_periodo_y_libera_la_cuenta()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver });
        await db.SaveChangesAsync();
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        var ordenes = CrearServicioOrdenes(db);
        var primera = await ordenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var segunda = await ordenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var voucher = await recepcion.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, true, Confirmar(primera.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);

        var antesRevision = await ordenes.ListarAsync(1, propietario, 1, 20);
        var rechazo = await revision.ResolverAsync(operador, voucher.Value.IdPublico, new SolicitudResolucionVoucher(false, "No se encontró el abono", null, null, null));
        var despuesRevision = await ordenes.ListarAsync(1, propietario, 1, 20);
        var nuevaEvidencia = await recepcion.RegistrarAsync(1, propietario, primera.Value.IdPublico, DestinoPrueba, true, Confirmar(primera.Value).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 2]);
        var cuenta = await db.Cuentas.SingleAsync();
        var resueltos = await revision.ListarResueltosAsync(operador, cuenta.IdPublico, false, 1, 20);
        var aprobados = await revision.ListarResueltosAsync(operador, cuenta.IdPublico, true, 1, 20);
        var ajenos = await revision.ListarResueltosAsync(operador, Guid.NewGuid(), null, 1, 20);
        var sinMfa = await revision.ListarResueltosAsync(propietario, cuenta.IdPublico, null, 1, 20);
        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, segunda.Value.IdPublico, Confirmar(segunda.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rechazo.Status, Is.True);
            Assert.That(antesRevision.Value.Items.Single(x => x.Orden.IdPublico == primera.Value.IdPublico).Voucher.PendienteRevision, Is.True);
            Assert.That(despuesRevision.Value.Items.Single(x => x.Orden.IdPublico == primera.Value.IdPublico).Voucher.Aprobado, Is.False);
            Assert.That(despuesRevision.Value.Items.Single(x => x.Orden.IdPublico == primera.Value.IdPublico).Voucher.MotivoResolucion, Is.EqualTo("No se encontró el abono"));
            Assert.That(nuevaEvidencia.Status, Is.False);
            Assert.That(nuevaEvidencia.Message, Does.Contain("nueva orden"));
            Assert.That(resueltos.Value.Items.Single().Motivo, Is.EqualTo("No se encontró el abono"));
            Assert.That(resueltos.Value.Items.Single().ResueltoPor, Is.EqualTo(operador));
            Assert.That(aprobados.Value.Items, Is.Empty);
            Assert.That(ajenos.Value.Items, Is.Empty);
            Assert.That(sinMfa.Status, Is.False);
            Assert.That((await db.Set<VoucherTransferencia>().SingleAsync()).Aprobado, Is.False);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.vouchers.rechazar"), Is.EqualTo(1));
            Assert.That(checkout.Status, Is.True);
        }
    }
}