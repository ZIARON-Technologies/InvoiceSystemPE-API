using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Checkout, cargos, notificaciones, incidencias y conciliación.</summary>
public sealed partial class CotizacionPlanesTests
{
    /// <summary>Preparar dos veces el checkout usa una sola orden externa y no activa el plan.</summary>
    [Test]
    public async Task Checkout_prepara_una_vez_sin_activar_suscripcion()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa();
        var servicio = CrearCheckout(db, pasarela);

        var primera = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var repetida = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var ajena = await servicio.ObtenerAsync(1, Guid.NewGuid(), orden.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Value.Estado, Is.EqualTo(EstadoIntentoPago.Preparado));
            Assert.That(primera.Value.ReferenciaProveedor, Is.EqualTo("ord_test_123"));
            Assert.That(repetida.Value.IdPublico, Is.EqualTo(primera.Value.IdPublico));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(ajena.Status, Is.False);
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
        }
    }

    /// <summary>Rechaza teléfonos mal formados antes de invocar al proveedor.</summary>
    [TestCase("+++++++")]
    [TestCase("123+4567")]
    [TestCase("++51987654321")]
    public async Task Checkout_rechaza_telefonos_mal_formados_sin_llamar_a_pasarela(string telefono)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa();
        var resultado = await CrearCheckout(db, pasarela).PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value) with { Telefono = telefono });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Invalid));
            Assert.That(pasarela.Llamadas, Is.Zero);
        }
    }

    /// <summary>Un fallo de red queda como resultado desconocido y jamás se reenvía automáticamente.</summary>
    [Test]
    public async Task Checkout_con_respuesta_perdida_no_reintenta()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { Falla = true };
        var servicio = CrearCheckout(db, pasarela);

        var primera = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var repetida = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(repetida.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(primera.Value.ClavePublica, Is.Null);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
        }
    }

    /// <summary>Una respuesta con importe incorrecto nunca se presenta como checkout listo.</summary>
    [Test]
    public async Task Checkout_con_importe_incorrecto_no_se_confirma()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCheckout(db, new PasarelaFalsa { ImporteIncorrecto = true });

        var resultado = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(resultado.Value.ReferenciaProveedor, Is.Null);
            Assert.That(resultado.Value.ClavePublica, Is.Null);
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
        }
    }

    /// <summary>Una sesión Izipay se reserva una sola vez, incluso si se pierde la respuesta.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Sesion_izipay_reserva_antes_de_consultar_y_no_repite(bool falla)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var creada = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        Assert.That(creada.Status, Is.True);
        var pasarela = new PasarelaSesionIzipayFalsa(falla);
        var servicio = new SesionIzipayService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new CuponesRepository(db), CrearServicio(db), null, pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, new OpcionesCheckoutIzipay { MinutosSesion = 15 }, TimeProvider.System);
        var entrada = new SolicitudSesionIzipay(true, Confirmar(creada.Value).Condiciones);

        var ajena = await servicio.PrepararAsync(1, Guid.NewGuid(), creada.Value.IdPublico, entrada);
        var primera = await servicio.PrepararAsync(1, propietario, creada.Value.IdPublico, entrada);
        var repetida = await servicio.PrepararAsync(1, propietario, creada.Value.IdPublico, entrada);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajena.Status, Is.False);
            Assert.That(primera.Status, Is.EqualTo(!falla));
            Assert.That(repetida.Status, Is.False);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
        }
        var intento = await db.Set<IntentoPago>().Include(x => x.SesionIzipay).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(intento.Estado, Is.EqualTo(falla ? EstadoIntentoPago.ResultadoDesconocido : EstadoIntentoPago.Preparado));
            Assert.That(intento.SesionIzipay, Is.Not.Null);
            Assert.That(intento.ReferenciaProveedor, Is.Null);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
        }
        if (!falla)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(primera.Value.Token, Has.Length.EqualTo(255));
                Assert.That(primera.Value.Transaccion, Is.EqualTo(intento.SesionIzipay.Transaccion));
            }
        }
    }

    /// <summary>
    /// Una notificación Izipay firmada y coincidente registra el pago y activa el período una sola vez; una firma
    /// alterada, otro importe o un código distinto de 00 no registran nada.
    /// </summary>
    [Test]
    public async Task Notificacion_izipay_firmada_activa_una_vez_y_rechaza_alteraciones()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var creada = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var sesion = new SesionIzipayService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new CuponesRepository(db), CrearServicio(db), null, new PasarelaSesionIzipayFalsa(false), new OpcionesCheckout { MinutosVigencia = 60 }, new OpcionesCheckoutIzipay { MinutosSesion = 15 }, TimeProvider.System, new PagosVerificadosRepository(db));
        var preparada = await sesion.PrepararAsync(1, propietario, creada.Value.IdPublico, new SolicitudSesionIzipay(true, Confirmar(creada.Value).Condiciones));
        Assert.That(preparada.Status, Is.True);
        var estadoInicial = await sesion.ObtenerAsync(1, propietario, creada.Value.IdPublico);
        var estadoAjeno = await sesion.ObtenerAsync(1, Guid.NewGuid(), creada.Value.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((preparada.Value.CodigoComercio, preparada.Value.Importe, preparada.Value.Moneda), Is.EqualTo(("4001061", 39m, "PEN")));
            Assert.That(estadoInicial.Value.Estado, Is.EqualTo("preparado"));
            Assert.That(estadoAjeno.Status, Is.False);
        }

        const string clave = "clave-hash-de-prueba-0123456789";
        var opciones = Microsoft.Extensions.Options.Options.Create(new InvoiceSystemPE.Infrastructure.Pagos.OpcionesSesionIzipay { Habilitado = true, NotificacionesHabilitadas = true, MaxBytesNotificacion = 65536, CodigoComercio = "4001061", ClaveHash = clave });
        var auditoria = new AuditoriaFalsa();
        var procesador = new ProcesadorNotificacionesIzipay(new InvoiceSystemPE.Infrastructure.Pagos.VerificadorNotificacionIzipay(opciones), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), auditoria, TimeProvider.System);
        var transaccion = preparada.Value.Transaccion;
        string Payload(string codigo, string importe) => System.Text.Json.JsonSerializer.Serialize(new
        {
            code = codigo,
            transactionId = transaccion,
            response = new { order = new[] { new { orderNumber = preparada.Value.NumeroOrden, currency = "PEN", amount = importe } }, card = new { pan = "511842******6017" }, merchant = new { merchantCode = "4001061" } }
        });
        static string Firmar(string texto) => Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(System.Text.Encoding.UTF8.GetBytes(clave), System.Text.Encoding.UTF8.GetBytes(texto)));
        NotificacionIzipayRecibida Notificacion(string payload, string firma) => new(transaccion, transaccion, payload, firma);

        var alterada = await procesador.ProcesarAsync(Notificacion(Payload("00", "39.00"), Firmar(Payload("00", "1.00"))));
        var otroImporte = await procesador.ProcesarAsync(Notificacion(Payload("00", "1.00"), Firmar(Payload("00", "1.00"))));
        var rechazada = await procesador.ProcesarAsync(Notificacion(Payload("05", "39.00"), Firmar(Payload("05", "39.00"))));
        Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        var valida = await procesador.ProcesarAsync(Notificacion(Payload("00", "39.00"), Firmar(Payload("00", "39.00"))));
        var repetida = await procesador.ProcesarAsync(Notificacion(Payload("00", "39.00"), Firmar(Payload("00", "39.00"))));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(alterada.Status, Is.False);
            Assert.That(otroImporte.Value, Is.False);
            Assert.That(rechazada.Value, Is.False);
            Assert.That(valida.Value, Is.True);
            Assert.That(repetida.Value, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Resultado == ResultadosAuditoria.Exito), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Any(x => x.Detalle?.Contains("511842") == true), Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.PagoVerificadoRegistrado), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.PeriodoPagadoAplicado), Is.EqualTo(1));
            Assert.That((await sesion.ObtenerAsync(1, propietario, creada.Value.IdPublico)).Value.Estado, Is.EqualTo("pago-registrado"));
        }
    }

    /// <summary>
    /// Un intento Izipay sin notificación no se puede cerrar antes de la gracia ni sin operador con MFA; al cerrarlo deja de
    /// bloquear nuevos pagos, queda auditado y un cobro tardío del mismo intento va a revisión sin activar nada.
    /// </summary>
    [Test]
    public async Task Cierre_de_intento_vencido_libera_la_cuenta_y_un_cobro_tardio_queda_en_revision()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        var operador = new Usuario { Id = 900, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash", Activo = true, MfaHabilitado = true };
        var sinMfa = new Usuario { Id = 901, Correo = "sinmfa@example.invalid", Nombres = "Sin", ApellidoPaterno = "Mfa", ApellidoMaterno = "Prueba", PasswordHash = "hash", Activo = true };
        db.AddRange(operador, sinMfa);
        await db.SaveChangesAsync();
        var creada = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var sesion = new SesionIzipayService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new CuponesRepository(db), CrearServicio(db), null, new PasarelaSesionIzipayFalsa(false), new OpcionesCheckout { MinutosVigencia = 60 }, new OpcionesCheckoutIzipay { MinutosSesion = 15 }, TimeProvider.System, new PagosVerificadosRepository(db));
        var preparada = await sesion.PrepararAsync(1, propietario, creada.Value.IdPublico, new SolicitudSesionIzipay(true, Confirmar(creada.Value).Condiciones));
        Assert.That(preparada.Status, Is.True);
        var repositorio = new IntentosPagoRepository(db);
        var ordenId = creada.Value.IdPublico;
        var gracia = TimeSpan.FromHours(24);
        var ahora = DateTime.UtcNow;

        var antes = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora);
        var operadorSinMfa = await repositorio.CerrarSinPagoAsync(ordenId, sinMfa.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var cerrado = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var repetido = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var otraOrden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var nuevaSesion = await sesion.PrepararAsync(1, propietario, otraOrden.Value.IdPublico, new SolicitudSesionIzipay(true, Confirmar(otraOrden.Value).Condiciones));
        var intentoCerrado = await db.Set<IntentoPago>().AsNoTracking().Include(x => x.Orden).SingleAsync(x => x.Orden.IdPublico == ordenId);
        var tardio = await new PagosVerificadosRepository(db).RegistrarAsync(new PagoVerificado { IntentoPagoId = intentoCerrado.Id, ReferenciaProveedor = "izipay:tardio", Importe = 39, Moneda = "PEN", VerificadoEl = ahora.AddDays(3) });
        var aplicado = await new AplicacionPagosRepository(db).AplicarDesdePruebaAsync(intentoCerrado.Orden.CuentaId, tardio.Id, ahora.AddDays(3));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(antes, Is.EqualTo(ResultadoCierreIntento.NoVencido));
            Assert.That(operadorSinMfa, Is.EqualTo(ResultadoCierreIntento.OperadorNoValido));
            Assert.That(cerrado, Is.EqualTo(ResultadoCierreIntento.Cerrado));
            Assert.That(repetido, Is.EqualTo(ResultadoCierreIntento.EstadoNoPermitido));
            Assert.That(intentoCerrado.Estado, Is.EqualTo(EstadoIntentoPago.CerradoSinPago));
            Assert.That(nuevaSesion.Status, Is.True, "Un intento cerrado ya no bloquea el pago de otra orden.");
            Assert.That(tardio.RevisionRequerida, Is.True);
            Assert.That(aplicado, Is.Null);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.IntentoCerradoSinPago), Is.EqualTo(1));
            Assert.That((await sesion.ObtenerAsync(1, propietario, ordenId)).Value.Estado, Is.EqualTo("en-revision"));
        }
    }

    /// <summary>Sin plazo de gracia configurado, plataforma no puede cerrar intentos.</summary>
    [Test]
    public async Task Cierre_de_intento_sin_plazo_configurado_queda_deshabilitado()
    {
        await using var db = CrearContexto();
        var servicio = new ConciliacionAdministrativaService(new UsuariosRepository(db), new IntentosPagoRepository(db), new AuditoriaFalsa(), new PasarelaFalsa(), new PasarelaCargosFalsa(), null, null, TimeProvider.System);

        var resultado = await servicio.CerrarSinPagoAsync(Guid.NewGuid(), Guid.NewGuid(), new SolicitudCierreIntento("Revisado", true));
        var sinConfirmar = await servicio.CerrarSinPagoAsync(Guid.NewGuid(), Guid.NewGuid(), new SolicitudCierreIntento("Revisado", false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Conflict));
            Assert.That(sinConfirmar.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Comun.ErrorType.Invalid));
        }
    }

    /// <summary>Un precio alterado antes de reservar impide iniciar un pago de la orden anterior.</summary>
    [Test]
    public async Task Reserva_rechaza_precio_inicial_modificado()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var creada = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        Assert.That(creada.Status, Is.True);
        var orden = await db.Set<OrdenContratacion>().SingleAsync();
        var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
        plan.PrecioMensual = 45;
        await db.SaveChangesAsync();
        var intento = new IntentoPago { OrdenContratacionId = orden.Id, AceptadoPor = propietario, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddMinutes(10), Estado = EstadoIntentoPago.Preparando };
        var repo = new IntentosPagoRepository(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repo.ReservarAsync(1, intento), Is.EqualTo(ResultadoReservaPago.ExisteOtraOrdenPendiente));
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
        }
        var voucher = new VoucherTransferencia { CuentaId = 1, OrdenContratacionId = orden.Id, DestinoTransferenciaId = (await db.Set<DestinoTransferencia>().SingleAsync()).Id, Ruta = "prueba", HashSha256 = new string('A', 64), TipoContenido = "image/png", Tamano = 8, EnviadoPor = propietario };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await new VouchersTransferenciaRepository(db, new AlmacenVouchersFalso()).RegistrarAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]), Is.Null);
            Assert.That(await db.Set<VoucherTransferencia>().CountAsync(), Is.Zero);
        }
        plan.PrecioMensual = 39;
        await db.SaveChangesAsync();
        Assert.That(await repo.ReservarAsync(1, intento), Is.EqualTo(ResultadoReservaPago.Creada));
    }

    /// <summary>Solo se registra una verificación cuando el proveedor confirma el pago con datos coincidentes.</summary>
    [Test]
    public async Task Verificacion_del_pago_activa_el_plan_de_manera_idempotente()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var plan = await db.Planes.SingleAsync(p => p.Codigo == "BASICO");
        plan.MaxEmpresas = 2;
        plan.PermiteApi = true;
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        plan.MaxEmpresas = 1;
        plan.PermiteApi = false;
        await db.SaveChangesAsync();
        var servicio = CrearCheckout(db, new PasarelaFalsa());
        await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        var primera = await servicio.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);
        var segunda = await servicio.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);
        var ajena = await servicio.VerificarPagoAsync(1, Guid.NewGuid(), orden.Value.IdPublico);
        var estado = await new SuscripcionesService(new SuscripcionesRepository(db), new SeguridadRepository(db), TimeProvider.System).ObtenerAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(primera.Value.PendienteAplicacion, Is.False);
            Assert.That(primera.Value.Inicio, Is.Not.Null);
            Assert.That(primera.Value.Fin, Is.EqualTo(primera.Value.Inicio.Value.AddMonths(1)));
            Assert.That(segunda.Value.IdPublico, Is.EqualTo(primera.Value.IdPublico));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).AceptadoPor, Is.EqualTo(propietario));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).AceptadoEl, Is.Not.Null);
            Assert.That(await db.Suscripciones.CountAsync(s => s.Estado == EstadoSuscripcion.Activa), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(estado.Value.MaxEmpresas, Is.EqualTo(2));
            Assert.That(estado.Value.PermiteApi, Is.True);
            Assert.That(ajena.Status, Is.False);
        }
    }

    /// <summary>Un pago anterior sin aceptación registrada queda conciliable y no activa el plan.</summary>
    [Test]
    public async Task Pago_sin_aceptacion_registrada_no_activa_el_plan()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCheckout(db, new PasarelaFalsa());
        await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var intento = await db.Set<IntentoPago>().SingleAsync();
        intento.AceptadoPor = null;
        intento.AceptadoEl = null;
        await db.SaveChangesAsync();

        var consultaCheckout = await servicio.ObtenerAsync(1, propietario, orden.Value.IdPublico);
        var preparacion = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(consultaCheckout.Status, Is.False);
            Assert.That(preparacion.Status, Is.False);
            Assert.That(resultado.Value.PendienteAplicacion, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una orden que el proveedor mantiene pendiente no registra un pago.</summary>
    [Test]
    public async Task Pago_pendiente_no_registra_verificacion()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCheckout(db, new PasarelaFalsa { EstadoConsulta = "pending" });
        await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>El estado pagado no basta si el importe consultado no coincide con la orden comercial.</summary>
    [Test]
    public async Task Pago_con_importe_distinto_no_registra_verificacion()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCheckout(db, new PasarelaFalsa { AlterarImporteAlConsultar = true });
        await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un cargo tokenizado de prueba requiere aceptación y programa el cambio una sola vez.</summary>
    [Test]
    public async Task Cargo_de_cambio_requiere_aceptacion_y_confirma_una_vez()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = DateTime.UtcNow.AddDays(-10);
        var fin = inicio.AddDays(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var orden = await servicio.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Anual, true, 390, Guid.NewGuid()));
        var pasarela = new PasarelaCargosFalsa();
        var cargos = CrearCargos(db, pasarela);
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud)).Status, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Value.IdPublico, new SolicitudAceptacionCambio(true, orden.Value))).Status, Is.True);
        }

        var primera = await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);
        var repetida = await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(repetida.Status, Is.True);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync(x => x.PagoVerificadoId != null)).Inicio, Is.EqualTo(fin));
        }
    }

    /// <summary>Un checkout de prueba confirmado programa el cambio una sola vez.</summary>
    [Test]
    public async Task Checkout_de_cambio_aceptado_programa_tras_confirmar_pago()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = DateTime.UtcNow.AddDays(-10);
        var fin = inicio.AddDays(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var orden = await servicio.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Anual, true, 390, Guid.NewGuid()));
        Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Value.IdPublico, new SolicitudAceptacionCambio(true, orden.Value))).Status, Is.True);
        var pasarela = new PasarelaFalsa { EstadoConsulta = "pending" };
        var checkout = CrearCheckout(db, pasarela);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value))).Status, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, orden.Value.IdPublico)).Status, Is.False);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
        pasarela.EstadoConsulta = "paid";
        var confirmado = await checkout.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);
        var repetido = await checkout.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmado.Status, Is.True);
            Assert.That(confirmado.Value.PendienteAplicacion, Is.False);
            Assert.That(confirmado.Value.Inicio, Is.EqualTo(fin));
            Assert.That(repetido.Value.IdPublico, Is.EqualTo(confirmado.Value.IdPublico));
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(2));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
        }
    }

    /// <summary>Un pago de cambio aceptado solo crea un período futuro y no se aplica dos veces.</summary>
    [Test]
    public async Task Pago_verificado_de_cambio_programa_una_vez()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = DateTime.UtcNow.AddDays(-10);
        var fin = inicio.AddDays(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var orden = await servicio.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Anual, true, 390, Guid.NewGuid()));
        Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Value.IdPublico, new SolicitudAceptacionCambio(true, orden.Value))).Status, Is.True);
        var entidad = await db.Set<OrdenContratacion>().SingleAsync();
        var intento = new IntentoPago { Orden = entidad, AceptadoPor = propietario, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddMinutes(30) };
        var pago = new PagoVerificado { IntentoPago = intento, ReferenciaProveedor = "pago-ficticio", Importe = 390, Moneda = "PEN", VerificadoEl = DateTime.UtcNow };
        db.Set<PagoVerificado>().Add(pago);
        await db.SaveChangesAsync();
        var repositorio = new AplicacionPagosRepository(db);

        pago.RevisionRequerida = true;
        await db.SaveChangesAsync();
        Assert.That(await repositorio.AplicarCambioAsync(1, pago.Id, DateTime.UtcNow), Is.Null);
        pago.RevisionRequerida = false;
        await db.SaveChangesAsync();

        var aplicado = await repositorio.AplicarCambioAsync(1, pago.Id, DateTime.UtcNow);
        var repetido = await repositorio.AplicarCambioAsync(1, pago.Id, DateTime.UtcNow);
        Assert.That(aplicado, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(aplicado.Id, Is.EqualTo(repetido.Id));
            Assert.That(aplicado.Inicio, Is.EqualTo(fin));
            Assert.That(actual.FechaFin, Is.EqualTo(fin));
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(2));
        }
    }

    /// <summary>El historial permite recuperar la orden propia sin revelar otras cuentas.</summary>
    [Test]
    public async Task Historial_de_ordenes_esta_aislado_y_refleja_el_pago()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        db.Set<OrdenContratacion>().Add(new OrdenContratacion { CuentaId = 2, PlanId = 2, CodigoPlan = "BASICO", NombrePlan = "Básico", Ciclo = "Mensual", Importe = 39, ClaveIdempotencia = Guid.NewGuid() });
        await db.SaveChangesAsync();
        var checkout = CrearCheckout(db, new PasarelaFalsa());
        await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        await checkout.VerificarPagoAsync(1, propietario, orden.Value.IdPublico);

        var listado = await CrearServicioOrdenes(db).ListarAsync(1, propietario, 1, 20);
        var ajeno = await CrearServicioOrdenes(db).ListarAsync(1, Guid.NewGuid(), 1, 20);
        var invalido = await CrearServicioOrdenes(db).ListarAsync(1, propietario, int.MaxValue, 100);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Status, Is.True);
            Assert.That(listado.Value.Total, Is.EqualTo(1));
            Assert.That(listado.Value.Items.Single().Orden.IdPublico, Is.EqualTo(orden.Value.IdPublico));
            Assert.That(listado.Value.Items.Single().PagoVerificado, Is.True);
            Assert.That(listado.Value.Items.Single().PendienteAplicacion, Is.False);
            Assert.That(ajeno.Status, Is.False);
            Assert.That(invalido.Status, Is.False);
        }
    }

    /// <summary>Una respuesta ambigua bloquea otro intento de la misma cuenta y evita enviar otra orden.</summary>
    [Test]
    public async Task Un_intento_ambiguo_impide_preparar_otra_orden_de_la_cuenta()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var servicioOrdenes = CrearServicioOrdenes(db);
        var primera = await servicioOrdenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var segunda = await servicioOrdenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { Falla = true };
        var servicio = CrearCheckout(db, pasarela);

        var primerIntento = await servicio.PrepararAsync(1, propietario, primera.Value.IdPublico, Confirmar(primera.Value));
        var segundoIntento = await servicio.PrepararAsync(1, propietario, segunda.Value.IdPublico, Confirmar(segunda.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primerIntento.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(segundoIntento.Status, Is.False);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>La conciliación administrativa consulta al proveedor y nunca reenvía una orden ambigua.</summary>
    [Test]
    public async Task Conciliacion_administrativa_verifica_referencia_y_no_duplica_cobro()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        db.Usuarios.Local.Single().MfaHabilitado = true;
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { FallaDespuesCrear = true };
        var checkout = CrearCheckout(db, pasarela);
        Assert.That((await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value))).Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
        var auditoria = new AuditoriaFalsa();
        var servicio = new ConciliacionAdministrativaService(new UsuariosRepository(db), new IntentosPagoRepository(db), auditoria, pasarela, new PasarelaCargosFalsa(), checkout, CrearCargos(db, new PasarelaCargosFalsa()), TimeProvider.System);

        var incorrecta = await servicio.ConciliarAsync(propietario, Guid.NewGuid(), new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        var referenciaIncorrecta = await servicio.ConciliarAsync(propietario, orden.Value.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_otra", "Revisión"));
        var primera = await servicio.ConciliarAsync(propietario, orden.Value.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        var repetida = await servicio.ConciliarAsync(propietario, orden.Value.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(incorrecta.Status, Is.False);
            Assert.That(referenciaIncorrecta.Status, Is.False);
            Assert.That(primera.Status, Is.True);
            Assert.That(repetida.Status, Is.True);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.pagos.conciliar"), Is.EqualTo(3));
        }
    }

    /// <summary>Un cargo confirmado se registra una vez y no admite otro medio para la misma orden.</summary>
    [Test]
    public async Task Cargo_tokenizado_verificado_activa_plan_sin_duplicar()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaCargosFalsa();
        var servicio = CrearCargos(db, pasarela);
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones };

        var ajeno = await servicio.CrearAsync(1, Guid.NewGuid(), orden.Value.IdPublico, solicitud);
        var primero = await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);
        var otroMedio = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Status, Is.False);
            Assert.That(primero.Value.Pago.PendienteAplicacion, Is.False);
            Assert.That(repetido.Value.Pago.IdPublico, Is.EqualTo(primero.Value.Pago.IdPublico));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(otroMedio.Status, Is.False);
        }
    }

    /// <summary>
    /// Con el contrato 3DS configurado, un desafío confirmado deja el intento en espera de autenticación sin cobrar; la
    /// continuación exige el mismo token y dispositivo, ocurre una sola vez y el pago se confirma consultando el cargo.
    /// </summary>
    [Test]
    public async Task Desafio_3ds_permite_una_sola_continuacion_con_los_mismos_datos()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaCargos3DSFalsa();
        var servicio = CrearCargos(db, pasarela);
        var ordenId = orden.Value.IdPublico;
        const string dispositivo = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones };
        static SolicitudAutenticacionCargo Autenticacion(string token, string disp) => new() { Token = token, DispositivoId = disp, Eci = "05", Xid = "eGlkZGVwcnVlYmE=", Cavv = "Y2F2dmRlcHJ1ZWJh", VersionProtocolo = "2.2.0", IdTransaccionServidorDirectorio = "9b1a2d3e-4f5a-4b7c-8d9e-0f1a2b3c4d5e" };

        var primero = await servicio.CrearAsync(1, propietario, ordenId, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, ordenId, solicitud);
        var otroToken = await servicio.ContinuarAutenticacionAsync(1, propietario, ordenId, Autenticacion("tkn_test_otro", dispositivo));
        var otroDispositivo = await servicio.ContinuarAutenticacionAsync(1, propietario, ordenId, Autenticacion("tkn_test_ficticio", "otro-dispositivo"));
        var ajeno = await servicio.ContinuarAutenticacionAsync(1, Guid.NewGuid(), ordenId, Autenticacion("tkn_test_ficticio", dispositivo));
        var sinValores = await servicio.ContinuarAutenticacionAsync(1, propietario, ordenId, new SolicitudAutenticacionCargo { Token = "tkn_test_ficticio", DispositivoId = dispositivo });
        var continuado = await servicio.ContinuarAutenticacionAsync(1, propietario, ordenId, Autenticacion("tkn_test_ficticio", dispositivo));
        var otraVez = await servicio.ContinuarAutenticacionAsync(1, propietario, ordenId, Autenticacion("tkn_test_ficticio", dispositivo));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Value.Estado, Is.EqualTo(EstadoIntentoPago.RequiereAutenticacion));
            Assert.That(primero.Value.Pago, Is.Null);
            Assert.That(repetido.Value.Estado, Is.EqualTo(EstadoIntentoPago.RequiereAutenticacion));
            Assert.That(otroToken.Status, Is.False);
            Assert.That(otroDispositivo.Status, Is.False);
            Assert.That(ajeno.Status, Is.False);
            Assert.That(sinValores.Status, Is.False);
            Assert.That(continuado.Value.Pago, Is.Not.Null);
            Assert.That(otraVez.Value.Pago.IdPublico, Is.EqualTo(continuado.Value.Pago.IdPublico));
            Assert.That(pasarela.Creaciones, Is.EqualTo(1));
            Assert.That(pasarela.Continuaciones, Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).HuellaAutenticacion, Has.Length.EqualTo(64).And.Not.Contain("tkn_test"));
        }
    }

    /// <summary>
    /// Si se pierde la respuesta de la continuación, el intento queda incierto y no se reenvía; sin contrato 3DS
    /// configurado la continuación está deshabilitada y un desafío deja el intento incierto.
    /// </summary>
    [Test]
    public async Task Continuacion_3ds_incierta_o_sin_contrato_no_cobra_de_nuevo()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var pasarela = new PasarelaCargos3DSFalsa { FallaContinuacion = true };
        var servicio = CrearCargos(db, pasarela);
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        const string dispositivo = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";
        var autenticacion = new SolicitudAutenticacionCargo { Token = "tkn_test_ficticio", DispositivoId = dispositivo, Eci = "05", Xid = "eGlk", Cavv = "Y2F2dg==", VersionProtocolo = "2.2.0", IdTransaccionServidorDirectorio = "9b1a2d3e" };

        await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        var perdida = await servicio.ContinuarAutenticacionAsync(1, propietario, orden.Value.IdPublico, autenticacion);
        var reintento = await servicio.ContinuarAutenticacionAsync(1, propietario, orden.Value.IdPublico, autenticacion);

        await using var otraDb = CrearContexto();
        var otroPropietario = PrepararDatos(otraDb);
        await otraDb.SaveChangesAsync();
        var sinContrato = new PasarelaCargos3DSFalsa { ContratoConfigurado = false };
        var otroServicio = CrearCargos(otraDb, sinContrato);
        var otraOrden = await CrearServicioOrdenes(otraDb).CrearAsync(1, otroPropietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var desafioSinContrato = await otroServicio.CrearAsync(1, otroPropietario, otraOrden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(otraOrden.Value).Condiciones });
        var continuacionDeshabilitada = await otroServicio.ContinuarAutenticacionAsync(1, otroPropietario, otraOrden.Value.IdPublico, autenticacion);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(perdida.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(reintento.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(pasarela.Continuaciones, Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(desafioSinContrato.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(continuacionDeshabilitada.Status, Is.False);
            Assert.That(sinContrato.Continuaciones, Is.Zero);
        }
    }

    /// <summary>Si se pierde la respuesta del cargo no se reenvía el token.</summary>
    [Test]
    public async Task Cargo_con_respuesta_ambigua_no_se_reenvia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaCargosFalsa { FallaDespuesCrear = true };
        var servicio = CrearCargos(db, pasarela);
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones };

        var primero = await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, solicitud);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Value.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(repetido.Value.Pago, Is.Null);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una notificación verificada recupera un cargo cuya respuesta se perdió sin reenviarlo.</summary>
    [Test]
    public async Task Evento_de_cargo_recupera_respuesta_perdida_sin_duplicar()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarelaCargos = new PasarelaCargosFalsa { FallaDespuesCrear = true };
        var cargos = CrearCargos(db, pasarelaCargos);
        await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        var pasarelaOrdenes = new PasarelaFalsa();
        var procesador = new ProcesadorEventosPago(new EventoCargoFalso(), pasarelaOrdenes, CrearCheckout(db, pasarelaOrdenes), pasarelaCargos, cargos);

        var primero = await procesador.ProcesarAsync("evt_test_cargo");
        var repetido = await procesador.ProcesarAsync("evt_test_cargo");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Status, Is.True);
            Assert.That(repetido.Status, Is.True);
            Assert.That(pasarelaCargos.Llamadas, Is.EqualTo(1));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).ReferenciaProveedor, Is.EqualTo("chr_test_123"));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una notificación de cargo en disputa no vincula ni aplica el pago.</summary>
    [Test]
    public async Task Evento_de_cargo_en_disputa_no_recupera_referencia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarelaCargos = new PasarelaCargosFalsa { FallaDespuesCrear = true, EnDisputa = true };
        var cargos = CrearCargos(db, pasarelaCargos);
        await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        var pasarelaOrdenes = new PasarelaFalsa();

        var resultado = await new ProcesadorEventosPago(new EventoCargoFalso(), pasarelaOrdenes, CrearCheckout(db, pasarelaOrdenes), pasarelaCargos, cargos).ProcesarAsync("evt_test_disputa");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).ReferenciaProveedor, Is.Null);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una reversión completa alcanza mejoras financiadas por crédito, sin bloquear períodos independientes.</summary>
    [TestCase(3900, true)]
    [TestCase(1000, false)]
    [TestCase(0, false)]
    public async Task Incidencia_afecta_mejora_financiada_con_credito(long devuelto, bool bloqueada)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var servicioOrdenes = CrearServicioOrdenes(db);
        var orden = await servicioOrdenes.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaCargosFalsa();
        var cargos = CrearCargos(db, pasarela);
        await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        var origen = await db.Set<PeriodoContratado>().SingleAsync();
        var mejoraOrden = new OrdenContratacion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, CodigoPlan = "PRO", NombrePlan = "Pro", Ciclo = origen.Ciclo.ToString(), ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = false, CreditoPropuesto = 10 };
        var mejora = new PeriodoContratado { CuentaId = 1, OrdenCambioSinCobro = mejoraOrden, Suscripcion = new Suscripcion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = origen.Inicio.AddMinutes(1), FechaFin = origen.Fin }, CodigoPlan = "PRO", NombrePlan = "Pro", Moneda = "PEN", Inicio = origen.Inicio.AddMinutes(1), Fin = origen.Fin };
        var ordenIndependiente = new OrdenContratacion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, CodigoPlan = "BASICO", NombrePlan = "Básico", Ciclo = origen.Ciclo.ToString(), ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = origen.Id, CambioAlFinalizar = true, CreditoPropuesto = 0 };
        var independiente = new PeriodoContratado { CuentaId = 1, OrdenCambioSinCobro = ordenIndependiente, Suscripcion = new Suscripcion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = origen.Fin, FechaFin = origen.Fin.AddMonths(1) }, CodigoPlan = "BASICO", NombrePlan = "Básico", Moneda = "PEN", Inicio = origen.Fin, Fin = origen.Fin.AddMonths(1) };
        db.AddRange(mejora, independiente);
        await db.SaveChangesAsync();
        var segundaOrden = new OrdenContratacion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, CodigoPlan = "FULL", NombrePlan = "Full", Ciclo = origen.Ciclo.ToString(), ClaveIdempotencia = Guid.NewGuid(), PeriodoOrigenId = mejora.Id, CambioAlFinalizar = false, CreditoPropuesto = 5 };
        var segundaMejora = new PeriodoContratado { CuentaId = 1, OrdenCambioSinCobro = segundaOrden, Suscripcion = new Suscripcion { CuentaId = 1, PlanId = origen.Suscripcion.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = origen.Inicio.AddMinutes(2), FechaFin = origen.Fin }, CodigoPlan = "FULL", NombrePlan = "Full", Moneda = "PEN", Inicio = origen.Inicio.AddMinutes(2), Fin = origen.Fin };
        db.Add(segundaMejora);
        await db.SaveChangesAsync();
        pasarela.ActualizarCargo(pasarela.Cargo with { CentimosDevueltos = devuelto, CentimosActuales = 3900 - devuelto });

        var aplicado = await new AplicacionPagosRepository(db).RegistrarIncidenciaAsync(pasarela.Cargo, DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(aplicado, Is.True);
            Assert.That(origen.BloqueadoPorPago, Is.EqualTo(bloqueada));
            Assert.That(mejora.BloqueadoPorPago, Is.EqualTo(bloqueada));
            Assert.That(segundaMejora.BloqueadoPorPago, Is.EqualTo(bloqueada));
            Assert.That(independiente.BloqueadoPorPago, Is.False);
            Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(1, origen.Id), Is.EqualTo(devuelto > 0));
            Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(1, mejora.Id), Is.EqualTo(devuelto > 0));
            Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(1, segundaMejora.Id), Is.EqualTo(devuelto > 0));
            Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(1, independiente.Id), Is.False);
            Assert.That(await new SuscripcionesRepository(db).CreditoObservadoAsync(2, origen.Id), Is.True);
        }

        if (devuelto == 1000)
        {
            var cotizador = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
            var cotizacion = await cotizador.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cotizacion.Status, Is.False);
                Assert.That(cotizacion.Message, Does.Contain("devolución"));
            }
        }
    }

    /// <summary>Una incidencia queda auditada; una devolución total o disputa suspenden el plan.</summary>
    [TestCase(1000, false, false)]
    [TestCase(3900, false, true)]
    [TestCase(0, true, true)]
    public async Task Evento_de_incidencia_se_registra_sin_duplicar(long devuelto, bool disputa, bool suspendido)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarelaCargos = new PasarelaCargosFalsa();
        var cargos = CrearCargos(db, pasarelaCargos);
        await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        pasarelaCargos.ActualizarCargo(pasarelaCargos.Cargo with { CentimosDevueltos = devuelto, CentimosActuales = 3900 - devuelto, EnDisputa = disputa });
        var pasarelaOrdenes = new PasarelaFalsa();
        var procesador = new ProcesadorEventosPago(new EventoCargoFalso(disputa ? "charge.update.succeeded" : "refund.creation.succeeded"), pasarelaOrdenes, CrearCheckout(db, pasarelaOrdenes), pasarelaCargos, cargos);

        var primera = await procesador.ProcesarAsync("evt_test_devolucion");
        var segunda = await procesador.ProcesarAsync("evt_test_devolucion");
        var suscripciones = new SuscripcionesService(new SuscripcionesRepository(db), new SeguridadRepository(db), TimeProvider.System);
        var estado = await suscripciones.ObtenerAsync(1);
        var emision = await suscripciones.PuedeEmitirAsync(1);
        var panel = await new PanelPlataformaRepository(db).ObtenerAsync(DateTime.UtcNow);
        var (items, total) = await new PanelPlataformaRepository(db).ListarIncidenciasAsync(1, 20);
        var historial = await CrearServicioOrdenes(db).ListarAsync(1, propietario, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(segunda.Status, Is.True);
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).CentimosDevueltos, Is.EqualTo(devuelto));
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).RevisionRequerida, Is.True);
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).DisputaDetectada, Is.EqualTo(disputa));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).BloqueadoPorPago, Is.EqualTo(suspendido));
            Assert.That(estado.Value.Estado, Is.EqualTo(suspendido ? EstadoSuscripcion.Suspendida : EstadoSuscripcion.Activa));
            Assert.That(emision.Status, Is.EqualTo(!suspendido));
            Assert.That(panel.Suspendidas, Is.EqualTo(suspendido ? 1 : 0));
            Assert.That(total, Is.EqualTo(1));
            Assert.That(items.Single().CentimosDevueltos, Is.EqualTo(devuelto));
            Assert.That(historial.Value.Items.Single().IncidenciaPago.ImporteDevuelto, Is.EqualTo(devuelto / 100m));
            Assert.That(historial.Value.Items.Single().IncidenciaPago.DisputaDetectada, Is.EqualTo(disputa));
            Assert.That(historial.Value.Items.Single().IncidenciaPago.RevisionRequerida, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.pagos.incidencia"), Is.EqualTo(1));
        }

        var pago = await db.Set<PagoVerificado>().SingleAsync();
        var aplicacion = new AplicacionPagosRepository(db);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await aplicacion.RegistrarRevisionAsync(pago.IdPublico, 1, "Revisado con el proveedor", DateTime.UtcNow), Is.True);
            Assert.That(await procesador.ProcesarAsync("evt_test_devolucion"), Is.Not.Null);
            Assert.That(pago.RevisionRequerida, Is.False);
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).BloqueadoPorPago, Is.EqualTo(suspendido));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.pagos.incidencia.revisar"), Is.EqualTo(1));
        }

        if (!disputa)
        {
            pasarelaCargos.ActualizarCargo(pasarelaCargos.Cargo with { EnDisputa = true });
            await procesador.ProcesarAsync("evt_test_disputa_nueva");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pago.RevisionRequerida, Is.True);
                Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).BloqueadoPorPago, Is.True);
            }
        }
    }

    /// <summary>Una reversión permanece visible tanto en el cargo consultado como en el historial de órdenes.</summary>
    [Test]
    public async Task Reversion_de_cargo_se_muestra_al_consultar_y_listar()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaCargosFalsa();
        var cargos = CrearCargos(db, pasarela);
        await cargos.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });
        pasarela.ActualizarCargo(pasarela.Cargo with { Capturado = false });
        Assert.That((await cargos.ProcesarIncidenciaAsync(pasarela.Cargo)).Status, Is.True);

        var detalle = await cargos.ConsultarAsync(1, propietario, orden.Value.IdPublico);
        var historial = await CrearServicioOrdenes(db).ListarAsync(1, propietario, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(detalle.Value.Pago.ReversionDetectada, Is.True);
            Assert.That(detalle.Value.Pago.RevisionRequerida, Is.True);
            Assert.That(historial.Value.Items.Single().IncidenciaPago.ReversionDetectada, Is.True);
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).BloqueadoPorPago, Is.True);
        }
    }

    /// <summary>Un cargo disputado nunca activa el plan automáticamente.</summary>
    [Test]
    public async Task Cargo_en_disputa_no_activa_plan()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCargos(db, new PasarelaCargosFalsa { EnDisputa = true });

        var resultado = await servicio.CrearAsync(1, propietario, orden.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Value).Condiciones });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Value.Pago, Is.Null);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una respuesta tardía no debe sobrescribir una referencia recuperada durante la preparación.</summary>
    [Test]
    public async Task Evento_durante_preparacion_no_es_sobrescrito_por_respuesta_tardia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var registro = await db.Set<OrdenContratacion>().SingleAsync(x => x.IdPublico == orden.Value.IdPublico);
        var repo = new IntentosPagoRepository(db);
        var intento = new IntentoPago { OrdenContratacionId = registro.Id, Estado = EstadoIntentoPago.Preparando, AceptadoPor = propietario, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddHours(1) };
        await repo.ReservarAsync(1, intento);
        var checkout = CrearCheckout(db, new PasarelaFalsa());

        var evento = await checkout.ProcesarOrdenConsultadaAsync(new OrdenPasarela("ord_test_123", 3900, "PEN", orden.Value.IdPublico.ToString("N"), "pending"));
        var final = await repo.FinalizarPreparacionAsync(intento.Id, null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(evento.Status, Is.True);
            Assert.That(final.Estado, Is.EqualTo(EstadoIntentoPago.Preparado));
            Assert.That(final.ReferenciaProveedor, Is.EqualTo("ord_test_123"));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un evento pendiente recupera una referencia perdida sin crear otra orden ni activar el plan.</summary>
    [Test]
    public async Task Evento_recupera_referencia_ambigua_y_aplica_solo_cuando_se_paga()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { FallaDespuesCrear = true, EstadoConsulta = "pending" };
        var checkout = CrearCheckout(db, pasarela);
        await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var procesador = new ProcesadorEventosPago(pasarela, pasarela, checkout);

        var pendiente = await procesador.ProcesarAsync("evt_test_pendiente");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pendiente.Status, Is.True);
            Assert.That(pendiente.Value, Is.False);
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).ReferenciaProveedor, Is.EqualTo("ord_test_123"));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        pasarela.EstadoConsulta = "paid";
        var pagado = await procesador.ProcesarAsync("evt_test_pagado");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagado.Status, Is.True);
            Assert.That(pagado.Value, Is.True);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una orden externa con importe incorrecto no se vincula al intento ambiguo.</summary>
    [Test]
    public async Task Evento_con_importe_distinto_no_recupera_referencia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { FallaDespuesCrear = true, EstadoConsulta = "pending", AlterarImporteAlConsultar = true };
        var checkout = CrearCheckout(db, pasarela);
        await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        var resultado = await new ProcesadorEventosPago(pasarela, pasarela, checkout).ProcesarAsync("evt_test_incorrecto");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).ReferenciaProveedor, Is.Null);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un evento consultado al proveedor solo aplica el pago una vez.</summary>
    [Test]
    public async Task Evento_de_pago_verificado_es_idempotente()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa();
        var checkout = CrearCheckout(db, pasarela);
        await checkout.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));
        var procesador = new ProcesadorEventosPago(pasarela, pasarela, checkout);

        var invalido = await procesador.ProcesarAsync("evt_live_ficticio");
        var primero = await procesador.ProcesarAsync("evt_test_ficticio");
        var repetido = await procesador.ProcesarAsync("evt_test_ficticio");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalido.Status, Is.False);
            Assert.That(primero.Status, Is.True);
            Assert.That(repetido.Status, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una referencia ambigua solo se vincula si el proveedor confirma el pago y los datos de la orden.</summary>
    [Test]
    public async Task Concilia_pago_ambiguo_solo_tras_verificarlo_con_el_proveedor()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var pasarela = new PasarelaFalsa { FallaDespuesCrear = true };
        var servicio = CrearCheckout(db, pasarela);
        await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value));

        var ajeno = await servicio.ConciliarAsync(1, Guid.NewGuid(), orden.Value.IdPublico, new SolicitudConciliacionPago("ord_test_123"));
        var incorrecta = await servicio.ConciliarAsync(1, propietario, orden.Value.IdPublico, new SolicitudConciliacionPago("ord_test_otra"));
        var primero = await servicio.ConciliarAsync(1, propietario, orden.Value.IdPublico, new SolicitudConciliacionPago("ord_test_123"));
        var repetido = await servicio.ConciliarAsync(1, propietario, orden.Value.IdPublico, new SolicitudConciliacionPago("ord_test_123"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Status, Is.False);
            Assert.That(incorrecta.Status, Is.False);
            Assert.That(primero.Status, Is.True);
            Assert.That(repetido.Value.IdPublico, Is.EqualTo(primero.Value.IdPublico));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una confirmación distinta no debe reservar un intento ni llamar a la pasarela.</summary>
    [Test]
    public async Task Checkout_rechaza_condiciones_distintas_o_sin_aceptacion()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var servicio = CrearCheckout(db, new PasarelaFalsa());
        var solicitud = Confirmar(orden.Value);

        var noAceptada = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, solicitud with { AceptaCondiciones = false });
        var alterada = await servicio.PrepararAsync(1, propietario, orden.Value.IdPublico, solicitud with { Condiciones = solicitud.Condiciones with { Importe = 1 } });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(noAceptada.Status, Is.False);
            Assert.That(alterada.Status, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
        }
    }
}