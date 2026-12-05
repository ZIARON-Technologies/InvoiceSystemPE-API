using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Consulta de planes con repositorios y modelo EF reales en memoria.</summary>
[TestFixture]
public sealed class CotizacionPlanesTests
{
    private static readonly Guid DestinoPrueba = Guid.NewGuid();

    /// <summary>La clave exige permisos explícitos, guarda un hash y conserva el aislamiento de empresa.</summary>
    [Test]
    public async Task Api_key_exige_permisos_y_solo_entrega_el_secreto_al_crearla()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var suscripcion = await db.Suscripciones.SingleAsync();
        suscripcion.Estado = EstadoSuscripcion.Activa;
        suscripcion.FechaInicio = DateTime.UtcNow.AddMinutes(-1);
        suscripcion.FechaFin = DateTime.UtcNow.AddDays(30);
        suscripcion.Plan.PermiteApi = true;
        await db.SaveChangesAsync();
        var hasher = new HasherClave();
        var seguridad = new SeguridadRepository(db);
        var servicio = new ApiKeysService(new ApiKeysRepository(db), seguridad, new SuscripcionesService(new SuscripcionesRepository(db), seguridad, TimeProvider.System), hasher, TimeProvider.System, new EmpresasRepository(db), new UsuariosRepository(db), new ClienteAuditoriaFalso());

        var sinPermisos = await servicio.CrearAsync(1, propietario, new SolicitudApiKey("Integración", AmbienteApiKey.Prueba, null));
        var creada = await servicio.CrearAsync(1, propietario, new SolicitudApiKey("Consulta", AmbienteApiKey.Prueba, null, true, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinPermisos.Exito, Is.False);
            Assert.That(creada.Exito, Is.True);
            Assert.That(creada.Valor.ApiKey.PermiteConsulta, Is.True);
            Assert.That(creada.Valor.ApiKey.PermiteEmision, Is.False);
        }
        var almacenada = await db.ApiKeys.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(almacenada.HashClave, Is.Not.EqualTo(creada.Valor.Clave));
            Assert.That(hasher.Verificar(almacenada.HashClave, creada.Valor.Clave), Is.True);
        }
        var listado = await servicio.ListarAsync(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Exito, Is.True);
            Assert.That(listado.Valor.Single().PermiteConsulta, Is.True);
        }
        suscripcion.FechaFin = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.ListarAsync(1)).Exito, Is.True);
            Assert.That((await servicio.CrearAsync(1, propietario, new SolicitudApiKey("Otra", AmbienteApiKey.Prueba, null, true, false))).Exito, Is.False);
            Assert.That((await servicio.RevocarAsync(2, propietario, creada.Valor.ApiKey.IdPublico)).Exito, Is.False);
            Assert.That((await servicio.RevocarAsync(1, propietario, creada.Valor.ApiKey.IdPublico)).Exito, Is.True);
            Assert.That((await db.ApiKeys.SingleAsync()).Revocada, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => (x.Accion == "api-key.creada" || x.Accion == "api-key.revocada") && x.UsuarioId == 1 && x.Ip == "203.0.113.7"), Is.EqualTo(2));
        }

        (await db.Usuarios.SingleAsync()).Activo = false;
        await db.SaveChangesAsync();
        Assert.That((await servicio.RevocarAsync(1, propietario, creada.Valor.ApiKey.IdPublico)).Exito, Is.False);
    }

    private sealed class ClienteAuditoriaFalso : IClienteActual
    {
        /// <inheritdoc />
        public string Ip
        {
            get
            {
                return "203.0.113.7";
            }
        }

        /// <inheritdoc />
        public string Navegador
        {
            get
            {
                return null;
            }
        }
    }

    private sealed class EventoCargoFalso(string tipo = "charge.creation.succeeded") : IPasarelaEventos
    {
        public Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(tipo.StartsWith("refund.", StringComparison.Ordinal)
                ? new EventoPasarela(id, tipo, "ref_test_123", "chr_test_123")
                : new EventoPasarela(id, tipo, "chr_test_123"));
        }
    }

    private sealed class PasarelaCargosFalsa : IPasarelaCargos
    {
        public int Llamadas { get; private set; }
        public bool FallaDespuesCrear { get; init; }
        public bool EnDisputa { get; init; }
        public CargoPasarela Cargo { get; private set; }

        public void ActualizarCargo(CargoPasarela cargo)
        {
            Cargo = cargo;
        }

        public bool Disponible()
        {
            return true;
        }

        public Task<CargoPasarela> CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            var centimos = (long)(solicitud.Importe * 100);
            Cargo = new CargoPasarela("chr_test_123", centimos, centimos, "PEN", solicitud.OrdenId, true, true, EnDisputa, 0);
            if (FallaDespuesCrear)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(Cargo);
        }

        public Task<CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Cargo);
        }
    }

    private sealed class PasarelaCargos3DSFalsa : IPasarelaCargos
    {
        public int Creaciones { get; private set; }
        public int Continuaciones { get; private set; }
        public bool FallaContinuacion { get; init; }
        public bool ContratoConfigurado { get; init; } = true;
        private CargoPasarela cargo;

        public bool Disponible()
        {
            return true;
        }

        public bool AutenticacionDisponible()
        {
            return ContratoConfigurado;
        }

        public Task<CargoPasarela> CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Creaciones++;
            throw new DesafioAutenticacionException();
        }

        public Task<CargoPasarela> ContinuarAsync(SolicitudCargoPasarela solicitud, DatosAutenticacion3DS autenticacion, CancellationToken cancellationToken = default)
        {
            Continuaciones++;
            var centimos = (long)(solicitud.Importe * 100);
            cargo = new CargoPasarela("chr_test_3ds", centimos, centimos, "PEN", solicitud.OrdenId, true, true, false, 0);
            if (FallaContinuacion)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(cargo);
        }

        public Task<CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(cargo);
        }
    }

    private sealed class AnalizadorFalso(ResultadoAnalisisArchivo resultado = ResultadoAnalisisArchivo.SinDetecciones) : IAnalizadorArchivos
    {
        public bool EstaConfigurado()
        {
            return resultado != ResultadoAnalisisArchivo.NoDisponible;
        }

        public Task<ResultadoAnalisisArchivo> AnalizarAsync(byte[] contenido, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(resultado);
        }
    }

    private sealed class AlmacenVouchersFalso : IAlmacenamientoArchivos
    {
        public Dictionary<string, byte[]> Archivos { get; } = [];

        public Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
        {
            Archivos[ruta] = contenido;
            return Task.CompletedTask;
        }

        public Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Archivos.GetValueOrDefault(ruta));
        }
    }

    private sealed class AuditoriaFalsa : IRegistroAuditoria
    {
        public List<Auditoria> Registros { get; } = [];

        public Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
        {
            Registros.Add(auditoria);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return ahora;
        }
    }

    private sealed class PasarelaSesionIzipayFalsa(bool falla) : IPasarelaSesionIzipay
    {
        public int Llamadas { get; private set; }

        public bool Disponible()
        {
            return true;
        }

        public DatosPublicosIzipay DatosPublicos()
        {
            return new DatosPublicosIzipay("4001061", null, null);
        }

        public Task<string> GenerarAsync(string transaccion, string orden, decimal importe, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            return falla ? throw new HttpRequestException("Respuesta de prueba perdida.") : Task.FromResult(new string('T', 255));
        }
    }

    private sealed class PasarelaFalsa : IPasarelaOrdenes, IPasarelaEventos
    {
        public int Llamadas { get; private set; }
        public bool Falla { get; init; }
        public bool FallaDespuesCrear { get; init; }
        public bool ImporteIncorrecto { get; init; }
        public string EstadoConsulta { get; set; } = "paid";
        public string Referencia { get; init; } = "ord_test_123";
        public bool AlterarImporteAlConsultar { get; init; }
        public OrdenPasarela OrdenCreada { get; private set; }
        public string TipoEvento { get; init; } = "order.status.changed";

        public Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new EventoPasarela(id, TipoEvento, OrdenCreada.Id));
        }

        public bool Disponible()
        {
            return true;
        }

        public string ClavePublica()
        {
            return "pk_test_ficticia";
        }

        public Task<OrdenPasarela> CrearAsync(SolicitudOrdenPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            if (Falla)
            {
                throw new HttpRequestException("Respuesta no recibida");
            }

            var centimos = (long)(solicitud.Importe * 100) + (ImporteIncorrecto ? 1 : 0);

            OrdenCreada = new OrdenPasarela(Referencia, centimos, "PEN", solicitud.OrdenId.ToString("N"), "pending");

            if (FallaDespuesCrear)
            {
                throw new HttpRequestException("Respuesta no recibida después de crear la orden.");
            }

            return Task.FromResult(OrdenCreada);
        }

        public Task<OrdenPasarela> ConsultarAsync(string referencia, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(OrdenCreada with { Estado = EstadoConsulta, Centimos = OrdenCreada.Centimos + (AlterarImporteAlConsultar ? 1 : 0) });
        }
    }

    /// <summary>El dueño consulta el precio elegido sin modificar su período de prueba.</summary>
    [TestCase(CicloFacturacion.Mensual, 39)]
    [TestCase(CicloFacturacion.Anual, 390)]
    public async Task Propietario_consulta_precio_sin_activar_plan(CicloFacturacion ciclo, decimal precio)
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();

        var resultado = await CrearServicio(db).ConsultarAsync(1, propietario, new SolicitudCotizacionPlan("BASICO", ciclo));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.True);
            Assert.That(resultado.Valor.ImporteReferencial, Is.EqualTo(precio));
            Assert.That(resultado.Valor.EsReferencial, Is.True);
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
            Assert.That((await db.Suscripciones.SingleAsync()).Plan.Codigo, Is.EqualTo("PRUEBA"));
        }
    }

    /// <summary>Una persona ajena a la cuenta no puede consultar la contratación.</summary>
    [Test]
    public async Task Usuario_ajeno_no_puede_cotizar()
    {
        await using var db = CrearContexto();
        PrepararDatos(db);
        await db.SaveChangesAsync();

        var resultado = await CrearServicio(db).ConsultarAsync(1, Guid.NewGuid(), new SolicitudCotizacionPlan("BASICO", CicloFacturacion.Mensual));

        Assert.That(resultado.Exito, Is.False);
    }

    /// <summary>No se calcula un cambio de un plan pagado sin información histórica para prorratear.</summary>
    [Test]
    public async Task Cambio_de_plan_pagado_no_inventa_prorrateo()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        (await db.Suscripciones.SingleAsync()).Estado = EstadoSuscripcion.Activa;
        await db.SaveChangesAsync();

        var resultado = await CrearServicio(db).ConsultarAsync(1, propietario, new SolicitudCotizacionPlan("BASICO", CicloFacturacion.Mensual));

        Assert.That(resultado.Exito, Is.False);
    }

    /// <summary>Un reintento conserva la misma orden y una clave reutilizada con otros datos se rechaza.</summary>
    [Test]
    public async Task Solicitud_es_idempotente_y_no_activa_el_plan()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var clave = Guid.NewGuid();
        var solicitud = new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, clave);

        var primera = await servicio.CrearAsync(1, propietario, solicitud);
        var repetida = await servicio.CrearAsync(1, propietario, solicitud);
        var distinta = await servicio.CrearAsync(1, propietario, solicitud with { Ciclo = CicloFacturacion.Anual, ImporteEsperado = 390 });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(repetida.Valor.IdPublico, Is.EqualTo(primera.Valor.IdPublico));
            Assert.That(distinta.Exito, Is.False);
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
        }
    }

    /// <summary>Si cambia el precio se exige volver a consultar antes de registrar una orden.</summary>
    [Test]
    public async Task Precio_desactualizado_no_genera_orden()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();

        var resultado = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 35, Guid.NewGuid()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un usuario ajeno no puede crear una orden aunque conozca la clave de un intento.</summary>
    [Test]
    public async Task Solicitud_ajena_no_accede_orden_existente()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var solicitud = new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid());
        var primera = await servicio.CrearAsync(1, propietario, solicitud);

        var ajena = await servicio.CrearAsync(1, Guid.NewGuid(), solicitud);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(ajena.Exito, Is.False);
        }
    }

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
            Assert.That(creado.Exito, Is.True, creado.Mensaje);
            Assert.That((await servicio.ListarAsync(operador)).Valor, Has.Count.EqualTo(1));
            Assert.That((await servicio.DesactivarAsync(operador, creado.Valor.IdPublico)).Exito, Is.True);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.DesactivarAsync(operador, creado.Valor.IdPublico)).Exito, Is.False);
            Assert.That((await repo.ListarAsync(false)), Is.Empty);
            Assert.That((await repo.ListarAsync(true)).Single().Activo, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.EntidadId == creado.Valor.IdPublico.ToString()), Is.EqualTo(2));
            Assert.That(await db.Auditorias.AnyAsync(x => x.Detalle != null && x.Detalle.Contains(datos.NumeroCuenta)), Is.False);
            Assert.That((await servicio.CrearAsync(Guid.NewGuid(), datos)).Exito, Is.False);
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
            Assert.That(resultado.Exito, Is.True);
            Assert.That(resultado.Valor.Configurada, Is.True);
            Assert.That(resultado.Valor.Cuentas.Single().Moneda, Is.EqualTo("PEN"));
            Assert.That(ajeno.Error, Is.EqualTo(InvoiceSystemPE.Application.Comun.TipoError.Prohibido));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        var medios = new DisponibilidadPagosService(servicio, new PasarelaFalsa(), new PasarelaCargosFalsa(), new OpcionesCheckout { MinutosVigencia = 30 });
        var disponibles = await medios.ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(disponibles.Exito, Is.True);
            Assert.That(disponibles.Valor.CheckoutPruebaConfigurado, Is.True);
            Assert.That(disponibles.Valor.CargoPruebaConfigurado, Is.True);
            Assert.That(disponibles.Valor.TransferenciaConfigurada, Is.True);
            Assert.That((await medios.ObtenerAsync(1, Guid.NewGuid())).Exito, Is.False);
        }
        var sinVigencia = await new DisponibilidadPagosService(servicio, new PasarelaFalsa(), new PasarelaCargosFalsa(), new OpcionesCheckout()).ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinVigencia.Valor.CheckoutPruebaConfigurado, Is.False);
            Assert.That(sinVigencia.Valor.CargoPruebaConfigurado, Is.False);
        }
        var sinAnalizador = await new InformacionTransferenciaService(new EmpresasRepository(db), destinos, opciones, new AnalizadorFalso(ResultadoAnalisisArchivo.NoDisponible)).ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinAnalizador.Valor.Configurada, Is.False);
            Assert.That(sinAnalizador.Valor.Cuentas, Is.Empty);
        }
        opciones.Habilitado = false;
        var deshabilitada = await servicio.ObtenerAsync(1, propietario);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(deshabilitada.Valor.Configurada, Is.False);
            Assert.That(deshabilitada.Valor.Cuentas, Is.Empty);
        }
    }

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

        var primera = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var repetida = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var ajena = await servicio.ObtenerAsync(1, Guid.NewGuid(), orden.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Valor.Estado, Is.EqualTo(EstadoIntentoPago.Preparado));
            Assert.That(primera.Valor.ReferenciaProveedor, Is.EqualTo("ord_test_123"));
            Assert.That(repetida.Valor.IdPublico, Is.EqualTo(primera.Valor.IdPublico));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(ajena.Exito, Is.False);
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
        var resultado = await CrearCheckout(db, pasarela).PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor) with { Telefono = telefono });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
            Assert.That(resultado.Error, Is.EqualTo(InvoiceSystemPE.Application.Comun.TipoError.Invalido));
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

        var primera = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var repetida = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(repetida.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(primera.Valor.ClavePublica, Is.Null);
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

        var resultado = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(resultado.Valor.ReferenciaProveedor, Is.Null);
            Assert.That(resultado.Valor.ClavePublica, Is.Null);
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
        Assert.That(creada.Exito, Is.True);
        var pasarela = new PasarelaSesionIzipayFalsa(falla);
        var servicio = new SesionIzipayService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), new CuponesRepository(db), CrearServicio(db), null, pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, new OpcionesCheckoutIzipay { MinutosSesion = 15 }, TimeProvider.System);
        var entrada = new SolicitudSesionIzipay(true, Confirmar(creada.Valor).Condiciones);

        var ajena = await servicio.PrepararAsync(1, Guid.NewGuid(), creada.Valor.IdPublico, entrada);
        var primera = await servicio.PrepararAsync(1, propietario, creada.Valor.IdPublico, entrada);
        var repetida = await servicio.PrepararAsync(1, propietario, creada.Valor.IdPublico, entrada);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajena.Exito, Is.False);
            Assert.That(primera.Exito, Is.EqualTo(!falla));
            Assert.That(repetida.Exito, Is.False);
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
                Assert.That(primera.Valor.Token, Has.Length.EqualTo(255));
                Assert.That(primera.Valor.Transaccion, Is.EqualTo(intento.SesionIzipay.Transaccion));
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
        var preparada = await sesion.PrepararAsync(1, propietario, creada.Valor.IdPublico, new SolicitudSesionIzipay(true, Confirmar(creada.Valor).Condiciones));
        Assert.That(preparada.Exito, Is.True);
        var estadoInicial = await sesion.ObtenerAsync(1, propietario, creada.Valor.IdPublico);
        var estadoAjeno = await sesion.ObtenerAsync(1, Guid.NewGuid(), creada.Valor.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((preparada.Valor.CodigoComercio, preparada.Valor.Importe, preparada.Valor.Moneda), Is.EqualTo(("4001061", 39m, "PEN")));
            Assert.That(estadoInicial.Valor.Estado, Is.EqualTo("preparado"));
            Assert.That(estadoAjeno.Exito, Is.False);
        }

        const string clave = "clave-hash-de-prueba-0123456789";
        var opciones = Microsoft.Extensions.Options.Options.Create(new InvoiceSystemPE.Infrastructure.Pagos.OpcionesSesionIzipay { Habilitado = true, NotificacionesHabilitadas = true, MaxBytesNotificacion = 65536, CodigoComercio = "4001061", ClaveHash = clave });
        var auditoria = new AuditoriaFalsa();
        var procesador = new ProcesadorNotificacionesIzipay(new InvoiceSystemPE.Infrastructure.Pagos.VerificadorNotificacionIzipay(opciones), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), auditoria, TimeProvider.System);
        var transaccion = preparada.Valor.Transaccion;
        string Payload(string codigo, string importe) => System.Text.Json.JsonSerializer.Serialize(new
        {
            code = codigo,
            transactionId = transaccion,
            response = new { order = new[] { new { orderNumber = preparada.Valor.NumeroOrden, currency = "PEN", amount = importe } }, card = new { pan = "511842******6017" }, merchant = new { merchantCode = "4001061" } }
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
            Assert.That(alterada.Exito, Is.False);
            Assert.That(otroImporte.Valor, Is.False);
            Assert.That(rechazada.Valor, Is.False);
            Assert.That(valida.Valor, Is.True);
            Assert.That(repetida.Valor, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Resultado == ResultadosAuditoria.Exito), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Any(x => x.Detalle?.Contains("511842") == true), Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.PagoVerificadoRegistrado), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.PeriodoPagadoAplicado), Is.EqualTo(1));
            Assert.That((await sesion.ObtenerAsync(1, propietario, creada.Valor.IdPublico)).Valor.Estado, Is.EqualTo("pago-registrado"));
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
        var preparada = await sesion.PrepararAsync(1, propietario, creada.Valor.IdPublico, new SolicitudSesionIzipay(true, Confirmar(creada.Valor).Condiciones));
        Assert.That(preparada.Exito, Is.True);
        var repositorio = new IntentosPagoRepository(db);
        var ordenId = creada.Valor.IdPublico;
        var gracia = TimeSpan.FromHours(24);
        var ahora = DateTime.UtcNow;

        var antes = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora);
        var operadorSinMfa = await repositorio.CerrarSinPagoAsync(ordenId, sinMfa.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var cerrado = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var repetido = await repositorio.CerrarSinPagoAsync(ordenId, operador.IdPublico, "Revisado en el panel", gracia, ahora.AddDays(3));
        var otraOrden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var nuevaSesion = await sesion.PrepararAsync(1, propietario, otraOrden.Valor.IdPublico, new SolicitudSesionIzipay(true, Confirmar(otraOrden.Valor).Condiciones));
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
            Assert.That(nuevaSesion.Exito, Is.True, "Un intento cerrado ya no bloquea el pago de otra orden.");
            Assert.That(tardio.RevisionRequerida, Is.True);
            Assert.That(aplicado, Is.Null);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == AccionesAuditoria.IntentoCerradoSinPago), Is.EqualTo(1));
            Assert.That((await sesion.ObtenerAsync(1, propietario, ordenId)).Valor.Estado, Is.EqualTo("en-revision"));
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
            Assert.That(resultado.Error, Is.EqualTo(InvoiceSystemPE.Application.Comun.TipoError.Conflicto));
            Assert.That(sinConfirmar.Error, Is.EqualTo(InvoiceSystemPE.Application.Comun.TipoError.Invalido));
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
        Assert.That(creada.Exito, Is.True);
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
        await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        var primera = await servicio.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);
        var segunda = await servicio.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);
        var ajena = await servicio.VerificarPagoAsync(1, Guid.NewGuid(), orden.Valor.IdPublico);
        var estado = await new SuscripcionesService(new SuscripcionesRepository(db), new SeguridadRepository(db), TimeProvider.System).ObtenerAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(primera.Valor.PendienteAplicacion, Is.False);
            Assert.That(primera.Valor.Inicio, Is.Not.Null);
            Assert.That(primera.Valor.Fin, Is.EqualTo(primera.Valor.Inicio.Value.AddMonths(1)));
            Assert.That(segunda.Valor.IdPublico, Is.EqualTo(primera.Valor.IdPublico));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).AceptadoPor, Is.EqualTo(propietario));
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).AceptadoEl, Is.Not.Null);
            Assert.That(await db.Suscripciones.CountAsync(s => s.Estado == EstadoSuscripcion.Activa), Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(estado.Valor.MaxEmpresas, Is.EqualTo(2));
            Assert.That(estado.Valor.PermiteApi, Is.True);
            Assert.That(ajena.Exito, Is.False);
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
        await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var intento = await db.Set<IntentoPago>().SingleAsync();
        intento.AceptadoPor = null;
        intento.AceptadoEl = null;
        await db.SaveChangesAsync();

        var consultaCheckout = await servicio.ObtenerAsync(1, propietario, orden.Valor.IdPublico);
        var preparacion = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.True);
            Assert.That(consultaCheckout.Exito, Is.False);
            Assert.That(preparacion.Exito, Is.False);
            Assert.That(resultado.Valor.PendienteAplicacion, Is.True);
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
        await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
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
        await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        var resultado = await servicio.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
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

        var resultado = await servicio.RegistrarAsync(1, propietario, orden.Valor.IdPublico, DestinoPrueba, true, Confirmar(orden.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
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
        var condiciones = Confirmar(primera.Valor).Condiciones;
        byte[] imagen = [137, 80, 78, 71, 13, 10, 26, 10, 1];

        var ajeno = await servicio.RegistrarAsync(1, Guid.NewGuid(), primera.Valor.IdPublico, DestinoPrueba, true, condiciones, imagen);
        var sinAceptar = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, false, condiciones, imagen);
        var invalido = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, true, condiciones, [1, 2, 3]);
        var sinDestino = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, Guid.Empty, true, condiciones, imagen);
        var destinoDesconocido = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, Guid.NewGuid(), true, condiciones, imagen);
        var primero = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, true, condiciones, imagen);
        (await db.Set<DestinoTransferencia>().SingleAsync()).Activo = false;
        await db.SaveChangesAsync();
        var repetido = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, true, condiciones, imagen);
        var destinoDistinto = await servicio.RegistrarAsync(1, propietario, primera.Valor.IdPublico, Guid.NewGuid(), true, condiciones, imagen);
        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, segunda.Valor.IdPublico, Confirmar(segunda.Valor));
        var auditoria = new AuditoriaFalsa();
        var revision = new RevisionVouchersService(new VouchersTransferenciaRepository(db, almacenamiento), new UsuariosRepository(db), almacenamiento, auditoria, new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var listadoSinMfa = await revision.ListarAsync(propietario, 1, 20);
        var descargaSinMfa = await revision.DescargarAsync(propietario, primero.Valor.IdPublico);
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        var listado = await revision.ListarAsync(propietario, 1, 20);
        var archivo = await revision.DescargarAsync(propietario, primero.Valor.IdPublico);
        almacenamiento.Archivos[almacenamiento.Archivos.Keys.Single()] = [0, 1, 2];
        var alterado = await revision.DescargarAsync(propietario, primero.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Exito, Is.False);
            Assert.That(sinAceptar.Exito, Is.False);
            Assert.That(invalido.Exito, Is.False);
            Assert.That(sinDestino.Exito, Is.False);
            Assert.That(destinoDesconocido.Exito, Is.False);
            Assert.That(primero.Exito, Is.True);
            Assert.That(primero.Valor.PendienteRevision, Is.True);
            Assert.That(primero.Valor.DestinoId, Is.EqualTo(DestinoPrueba));
            Assert.That(repetido.Valor.IdPublico, Is.EqualTo(primero.Valor.IdPublico));
            Assert.That(destinoDistinto.Exito, Is.False);
            Assert.That(almacenamiento.Archivos, Has.Count.EqualTo(1));
            Assert.That((await db.Suscripciones.SingleAsync()).Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(checkout.Exito, Is.False);
            Assert.That(listadoSinMfa.Exito, Is.False);
            Assert.That(descargaSinMfa.Exito, Is.False);
            Assert.That(listado.Valor.Total, Is.EqualTo(1));
            Assert.That(listado.Valor.Items.Single().Destino.IdPublico, Is.EqualTo(DestinoPrueba));
            Assert.That(archivo.Valor.TipoContenido, Is.EqualTo("application/octet-stream"));
            Assert.That(archivo.Valor.Contenido, Is.EqualTo(imagen));
            Assert.That(alterado.Exito, Is.False);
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
        var resultado = await servicio.RegistrarAsync(1, propietario, orden.Valor.IdPublico, DestinoPrueba, true, Confirmar(orden.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.True, resultado.Mensaje);
            Assert.That(resultado.Valor.PendienteRevision, Is.True);
            Assert.That(resultado.Valor.DestinoActivo, Is.False);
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
        var noAceptado = await recepcion.RegistrarAsync(1, propietario, orden.Valor.IdPublico, DestinoPrueba, true, Confirmar(orden.Valor).Condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(noAceptado.Exito, Is.False);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Valor.IdPublico, new SolicitudAceptacionCambio(true, orden.Valor))).Exito, Is.True);
        }
        var voucher = await recepcion.RegistrarAsync(1, propietario, orden.Valor.IdPublico, DestinoPrueba, true, Confirmar(orden.Valor).Condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Exito, Is.True);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;

        var aprobado = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(aprobado.Exito, Is.True);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync(x => x.VoucherTransferenciaId != null)).Inicio, Is.EqualTo(fin));
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m))).Exito, Is.False);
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
        var voucher = await recepcion.RegistrarAsync(1, propietario, orden.Valor.IdPublico, DestinoPrueba, true, Confirmar(orden.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var solicitud = new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 39m);

        var entidadInexistente = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud with { EntidadBancaria = "NO-EXISTE" });
        var entidadDistinta = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud with { EntidadBancaria = "BANCO1" });
        var bancoDistinto = await db.Set<EntidadFinanciera>().SingleAsync(x => x.Codigo == "BANCO1");
        var rechazoDirecto = await repo.ResolverAsync(voucher.Valor.IdPublico, operador, true, "Abono confirmado", bancoDistinto.Id, new string('A', 64), 39m, DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(entidadDistinta.Exito, Is.False);
            Assert.That(rechazoDirecto, Is.EqualTo(ResultadoResolucionVoucher.Conflicto));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That((await repo.ObtenerPendienteAsync(voucher.Valor.IdPublico)), Is.Not.Null);
        }
        var importeErrado = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud with { ImporteConfirmado = 10m });
        var aprobado = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud);
        var repetido = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud);
        var estado = await recepcion.ObtenerAsync(1, propietario, orden.Valor.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(importeErrado.Exito, Is.False);
            Assert.That(entidadInexistente.Exito, Is.False);
            Assert.That(aprobado.Exito, Is.True);
            Assert.That(repetido.Exito, Is.False);
            Assert.That(estado.Valor.Aprobado, Is.True);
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
        var voucher = await recepcion.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, true, Confirmar(primera.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);

        var antesRevision = await ordenes.ListarAsync(1, propietario, 1, 20);
        var rechazo = await revision.ResolverAsync(operador, voucher.Valor.IdPublico, new SolicitudResolucionVoucher(false, "No se encontró el abono", null, null, null));
        var despuesRevision = await ordenes.ListarAsync(1, propietario, 1, 20);
        var nuevaEvidencia = await recepcion.RegistrarAsync(1, propietario, primera.Valor.IdPublico, DestinoPrueba, true, Confirmar(primera.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 2]);
        var cuenta = await db.Cuentas.SingleAsync();
        var resueltos = await revision.ListarResueltosAsync(operador, cuenta.IdPublico, false, 1, 20);
        var aprobados = await revision.ListarResueltosAsync(operador, cuenta.IdPublico, true, 1, 20);
        var ajenos = await revision.ListarResueltosAsync(operador, Guid.NewGuid(), null, 1, 20);
        var sinMfa = await revision.ListarResueltosAsync(propietario, cuenta.IdPublico, null, 1, 20);
        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, segunda.Valor.IdPublico, Confirmar(segunda.Valor));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rechazo.Exito, Is.True);
            Assert.That(antesRevision.Valor.Items.Single(x => x.Orden.IdPublico == primera.Valor.IdPublico).Voucher.PendienteRevision, Is.True);
            Assert.That(despuesRevision.Valor.Items.Single(x => x.Orden.IdPublico == primera.Valor.IdPublico).Voucher.Aprobado, Is.False);
            Assert.That(despuesRevision.Valor.Items.Single(x => x.Orden.IdPublico == primera.Valor.IdPublico).Voucher.MotivoResolucion, Is.EqualTo("No se encontró el abono"));
            Assert.That(nuevaEvidencia.Exito, Is.False);
            Assert.That(nuevaEvidencia.Mensaje, Does.Contain("nueva orden"));
            Assert.That(resueltos.Valor.Items.Single().Motivo, Is.EqualTo("No se encontró el abono"));
            Assert.That(resueltos.Valor.Items.Single().ResueltoPor, Is.EqualTo(operador));
            Assert.That(aprobados.Valor.Items, Is.Empty);
            Assert.That(ajenos.Valor.Items, Is.Empty);
            Assert.That(sinMfa.Exito, Is.False);
            Assert.That((await db.Set<VoucherTransferencia>().SingleAsync()).Aprobado, Is.False);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.vouchers.rechazar"), Is.EqualTo(1));
            Assert.That(checkout.Exito, Is.True);
        }
    }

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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var solicitud = new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid());
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, solicitud);
        Assert.That(reservada.Exito, Is.True);
        var datos = reservada.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), ordenes, new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        var voucher = await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Exito, Is.True);
            Assert.That((await ordenes.LiberarCuponAsync(1, propietario, datos.Orden.IdPublico)).Exito, Is.False);
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, new SolicitudResolucionVoucher(false, "No se encontró el abono", null, null, null))).Exito, Is.True);
            Assert.That((await ordenes.LiberarCuponAsync(1, propietario, datos.Orden.IdPublico)).Exito, Is.True);
            Assert.That((await ordenes.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() })).Exito, Is.True);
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var inicial = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "GRATIS", 39, 39, Guid.NewGuid()));
        var datos = inicial.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Exito, Is.True);
        var renovacion = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 0, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacion.Exito, Is.True);
            Assert.That(renovacion.Valor.DescuentoPromocional, Is.EqualTo(39));
            Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Valor.IdPublico)).Exito, Is.False);
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, renovacion.Valor.IdPublico, new SolicitudAceptacionCambio(true, renovacion.Valor))).Exito, Is.True);
        }
        Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Valor.IdPublico)).Exito, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCambioSinCobroAsync(1, propietario, renovacion.Valor.IdPublico)).Exito, Is.True);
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "GRATIS", 39, 39, Guid.NewGuid()));
        Assert.That(reservada.Exito, Is.True);
        var datos = reservada.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, false, condiciones)).Exito, Is.False);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones with { Importe = 1 })).Exito, Is.False);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, Guid.NewGuid(), datos.Orden.IdPublico, true, condiciones)).Exito, Is.False);
        }
        var fueraDeVigencia = await new AplicacionPagosRepository(db).AplicarCuponSinCobroAsync(1, datos.Orden.IdPublico, propietario, datos.ReservaVenceEl.Value.AddSeconds(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fueraDeVigencia, Is.Null);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.Zero);
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Exito, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ordenes.AplicarCuponSinCobroAsync(1, propietario, datos.Orden.IdPublico, true, condiciones)).Exito, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).ValorParaCredito, Is.Zero);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.aplicar"), Is.EqualTo(1));
        }

        var cotizaciones = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
        var cotizacion = await cotizaciones.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true));
        Assert.That(cotizacion.Exito, Is.True);
        var renovacion = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, cotizacion.Valor.ImporteReferencial, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacion.Exito, Is.True);
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, renovacion.Valor.IdPublico, new SolicitudAceptacionCambio(true, renovacion.Valor))).Exito, Is.True);
        }
        var checkout = CrearCheckout(db, new PasarelaFalsa());
        Assert.That((await checkout.PrepararAsync(1, propietario, renovacion.Valor.IdPublico, Confirmar(renovacion.Valor))).Exito, Is.True);
        var pago = await checkout.VerificarPagoAsync(1, propietario, renovacion.Valor.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pago.Exito, Is.True);
            Assert.That(pago.Valor.PendienteAplicacion, Is.False);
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var reservada = await CrearServicioOrdenes(db).CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Exito, Is.True);
        var datos = reservada.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var almacenamiento = new AlmacenVouchersFalso();
        var repo = new VouchersTransferenciaRepository(db, almacenamiento);
        var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
        byte[] imagen = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        Assert.That((await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } }, imagen)).Exito, Is.False);
        var voucher = await recepcion.RegistrarAsync(1, propietario, datos.Orden.IdPublico, DestinoPrueba, true, condiciones, imagen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Exito, Is.True);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Reservada));
        }
        var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        var solicitud = new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud with { ImporteConfirmado = 39m })).Exito, Is.False);
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud)).Exito, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, solicitud)).Exito, Is.False);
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reservada = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Exito, Is.True);
        var datos = reservada.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var pasarela = new PasarelaFalsa { EstadoConsulta = "pending" };
        var checkout = CrearCheckout(db, pasarela);
        var alterada = new SolicitudCheckout("+51999999999", true, condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } });
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, alterada)).Exito, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, new SolicitudCheckout("+51999999999", true, condiciones))).Exito, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico)).Exito, Is.False);
            Assert.That((await db.Set<RedencionCupon>().SingleAsync()).Estado, Is.EqualTo(EstadoRedencionCupon.Reservada));
        }
        pasarela.EstadoConsulta = "paid";

        var pago = await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico);
        var repetido = await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pago.Exito, Is.True);
            Assert.That(pago.Valor.Importe, Is.EqualTo(35.10m));
            Assert.That(pago.Valor.PendienteAplicacion, Is.False);
            Assert.That(repetido.Valor.IdPublico, Is.EqualTo(pago.Valor.IdPublico));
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
            Assert.That(historial.Valor.Items.Single().EstadoCupon, Is.EqualTo(EstadoRedencionCupon.Aplicada));
            Assert.That(historial.Valor.Items.Single().Cupon, Is.EqualTo(condiciones.Cupon));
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var reservada = await CrearServicioOrdenes(db).CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservada.Exito, Is.True);
        var datos = reservada.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var pasarela = new PasarelaCargosFalsa();
        var servicio = CrearCargos(db, pasarela);
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = condiciones with { Cupon = condiciones.Cupon with { Descuento = 1 } } };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud)).Exito, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
        }
        solicitud.Condiciones = condiciones;

        var primero = await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, datos.Orden.IdPublico, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Exito, Is.True);
            Assert.That(primero.Valor.Pago.Importe, Is.EqualTo(35.10m));
            Assert.That(primero.Valor.Pago.PendienteAplicacion, Is.False);
            Assert.That(repetido.Valor.Pago.IdPublico, Is.EqualTo(primero.Valor.Pago.IdPublico));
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
        Assert.That((await administracion.CrearAsync(propietario, cupon)).Exito, Is.True);
        var servicio = CrearServicioOrdenes(db);
        var solicitud = new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "PROMO10", 39m, 3.90m, Guid.NewGuid());

        var primera = await servicio.CrearConCuponAsync(1, propietario, solicitud);
        var repetida = await servicio.CrearConCuponAsync(1, propietario, solicitud);
        var sinCupo = await servicio.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() });
        var distinta = await servicio.CrearConCuponAsync(1, propietario, solicitud with { DescuentoEsperado = 1 });
        var ajena = await servicio.CrearConCuponAsync(1, Guid.NewGuid(), solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(primera.Valor.Orden.Importe, Is.EqualTo(35.10m));
            Assert.That(repetida.Valor.Orden.IdPublico, Is.EqualTo(primera.Valor.Orden.IdPublico));
            Assert.That(sinCupo.Exito, Is.False);
            Assert.That(distinta.Exito, Is.False);
            Assert.That(ajena.Exito, Is.False);
            Assert.That(await db.Set<RedencionCupon>().CountAsync(), Is.EqualTo(1));
        }
        var normal = await servicio.CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 35.10m, solicitud.ClaveIdempotencia));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(normal.Exito, Is.False);
            Assert.That((await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Valor.Orden.IdPublico, Confirmar(primera.Valor.Orden))).Exito, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
            Assert.That((await servicio.LiberarCuponAsync(1, Guid.NewGuid(), primera.Valor.Orden.IdPublico)).Exito, Is.False);
            Assert.That((await servicio.LiberarCuponAsync(1, propietario, primera.Valor.Orden.IdPublico)).Exito, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.LiberarCuponAsync(1, propietario, primera.Valor.Orden.IdPublico)).Exito, Is.True);
            Assert.That((await servicio.CrearConCuponAsync(1, propietario, solicitud)).Exito, Is.False);
            Assert.That((await servicio.CrearConCuponAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() })).Exito, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.liberar"), Is.EqualTo(1));
        }
        var pendiente = await db.Set<RedencionCupon>().SingleAsync(x => x.Estado == EstadoRedencionCupon.Reservada);
        var ordenPendiente = await db.Set<OrdenContratacion>().SingleAsync(x => x.Id == pendiente.OrdenId);
        db.Set<IntentoPago>().Add(new IntentoPago { OrdenContratacionId = ordenPendiente.Id, Estado = EstadoIntentoPago.ResultadoDesconocido, ExpiraEl = DateTime.UtcNow.AddMinutes(1) });
        await db.SaveChangesAsync();
        Assert.That((await servicio.LiberarCuponAsync(1, propietario, ordenPendiente.IdPublico)).Exito, Is.False);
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
        Assert.That((await administracion.CrearAsync(propietario, solicitud)).Exito, Is.True);
        var servicio = new CotizacionCuponService(CrearServicio(db), new SeguridadRepository(db), repo, reloj);
        var entrada = new SolicitudCotizacionCupon("BASICO", CicloFacturacion.Mensual, "promo10");

        var resultado = await servicio.ConsultarAsync(1, propietario, entrada);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.True);
            Assert.That(resultado.Valor.Descuento, Is.EqualTo(3.90m));
            Assert.That(resultado.Valor.Total, Is.EqualTo(35.10m));
            Assert.That(resultado.Valor.EsReferencial, Is.True);
            Assert.That((await servicio.ConsultarAsync(1, Guid.NewGuid(), entrada)).Exito, Is.False);
            Assert.That((await servicio.ConsultarAsync(1, propietario, entrada with { CodigoCupon = "NO-EXISTE" })).Exito, Is.False);
            Assert.That(await db.Set<RedencionCupon>().CountAsync(), Is.Zero);
        }

        var parcial = solicitud with { Codigo = "PARCIAL", DuracionMeses = null, DuracionDias = 15, MaxUsos = null };
        Assert.That((await administracion.CrearAsync(propietario, parcial)).Exito, Is.True);
        var simulacionParcial = await servicio.ConsultarAsync(1, propietario, entrada with { CodigoCupon = "PARCIAL" });
        var descuentoEsperado = decimal.Round(39m * 0.10m * 15m / (decimal)(ahora.AddMonths(1) - ahora).TotalDays, 2, MidpointRounding.AwayFromZero);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(simulacionParcial.Valor.Descuento, Is.EqualTo(descuentoEsperado));
            Assert.That(simulacionParcial.Valor.FinCoberturaReferencial, Is.EqualTo(ahora.AddDays(15)));
        }

        var cupon = await db.Set<CuponPromocional>().SingleAsync(x => x.Codigo == "PROMO10");
        var reserva = new RedencionCupon { CuponId = cupon.Id, CuentaId = 1, OrdenId = 123, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = ahora.AddMinutes(-1), Porcentaje = 10, Descuento = 3.90m };
        db.Set<RedencionCupon>().Add(reserva);
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, entrada)).Exito, Is.False);
        reserva.Estado = EstadoRedencionCupon.Liberada;
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, entrada)).Exito, Is.True);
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
        Assert.That((await servicio.CrearAsync(operadorId, solicitud)).Exito, Is.False);
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.CrearAsync(operadorId, solicitud with { DuracionDias = 10 })).Exito, Is.False);
            Assert.That((await servicio.CrearAsync(operadorId, solicitud with { CodigoPlan = "PRUEBA" })).Exito, Is.False);
        }

        var creado = await servicio.CrearAsync(operadorId, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(creado.Exito, Is.True);
            Assert.That(creado.Valor.Codigo, Is.EqualTo("BIENVENIDA-10"));
            Assert.That((await servicio.CrearAsync(operadorId, solicitud)).Exito, Is.False);
            Assert.That((await CrearServicio(db).ConsultarAsync(1, operadorId, new SolicitudCotizacionPlan("BASICO", CicloFacturacion.Mensual))).Valor.ImporteReferencial, Is.EqualTo(39));
            Assert.That((await servicio.DesactivarAsync(operadorId, creado.Valor.IdPublico)).Exito, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.DesactivarAsync(operadorId, creado.Valor.IdPublico)).Exito, Is.True);
            Assert.That((await servicio.ListarAsync()).Single().Activo, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.cupones.crear"), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.cupones.desactivar"), Is.EqualTo(1));
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>El catálogo comercial exige MFA, conserva versiones y audita modificaciones.</summary>
    [Test]
    public async Task Catalogo_de_planes_valida_version_y_protege_demo()
    {
        await using var db = CrearContexto();
        var operadorId = PrepararDatos(db);
        await db.SaveChangesAsync();
        var operador = await db.Usuarios.SingleAsync();
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = operador.Id, Codigo = PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var servicio = new PlanesComercialesService(new PlanesComercialesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        var cambios = new CambiosPlanComercial("Básico actualizado", "Para negocios", 45, 450, 1, 2, 1000, false, true, null);

        Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Exito, Is.False);
        operador.MfaHabilitado = true;
        await db.SaveChangesAsync();
        var ordenAnterior = await CrearServicioOrdenes(db).CrearAsync(1, operadorId, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordenAnterior.Exito, Is.True);
            Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Exito, Is.True);
        }
        Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Exito, Is.False);
        var demoConApi = new CambiosPlanComercial("Prueba", "Conoce el sistema", 0, 0, 3, 2, 100, true, true, null);
        Assert.That((await servicio.ActualizarAsync(operadorId, "PRUEBA", demoConApi)).Exito, Is.False);
        var planes = await servicio.ListarAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(planes.Single(x => x.Codigo == "BASICO").PrecioMensual, Is.EqualTo(45));
            Assert.That(planes.Single(x => x.Codigo == "BASICO").Version, Is.Not.Null);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).Importe, Is.EqualTo(39));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.planes.actualizar"), Is.EqualTo(1));
        }

        var version = planes.Single(x => x.Codigo == "BASICO").Version;
        var duplicados = new CambiosBeneficiosPlan(version, ["Ventas", "ventas"]);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", duplicados)).Exito, Is.False);
        var beneficios = new CambiosBeneficiosPlan(version, [" Facturas ", "Reportes"]);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", beneficios)).Exito, Is.True);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", beneficios)).Exito, Is.False);
        var actualizado = (await servicio.ListarAsync()).Single(x => x.Codigo == "BASICO");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actualizado.Beneficios, Is.EqualTo(["Facturas", "Reportes"]));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.planes.beneficios"), Is.EqualTo(1));
        }
    }

    /// <summary>El catálogo financiero conserva su código estable y audita altas y cambios.</summary>
    [Test]
    public async Task Catalogo_financiero_impide_duplicados_y_conserva_codigo()
    {
        await using var db = CrearContexto();
        var operador = PrepararDatos(db);
        await db.SaveChangesAsync();
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = (await db.Usuarios.SingleAsync()).Id, Codigo = PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var servicio = new EntidadesFinancierasService(new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), new UsuariosRepository(db), TimeProvider.System);

        var creada = await servicio.CrearAsync(operador, new SolicitudEntidadFinanciera("banco-1", "Entidad uno"));
        var repetida = await servicio.CrearAsync(operador, new SolicitudEntidadFinanciera("BANCO-1", "Otra entidad"));
        var actualizada = await servicio.ActualizarAsync(operador, creada.Valor.IdPublico, new ActualizacionEntidadFinanciera("Entidad renovada", false));
        var listado = await servicio.ListarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creada.Exito, Is.True);
            Assert.That(repetida.Exito, Is.False);
            Assert.That(actualizada.Exito, Is.True);
            Assert.That(listado.Single(x => x.Codigo == "BANCO-1").Codigo, Is.EqualTo("BANCO-1"));
            Assert.That(listado.Single(x => x.Codigo == "BANCO-1").Activa, Is.False);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion.StartsWith("plataforma.entidades.")), Is.EqualTo(2));
        }
    }

    /// <summary>El panel considera solo períodos iniciados y distingue prueba, plan y vencimiento.</summary>
    [Test]
    public async Task Panel_de_plataforma_no_considera_futuras_como_vigentes()
    {
        await using var db = CrearContexto();
        var ahora = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
        var propietario = PrepararDatos(db);
        db.Suscripciones.Local.Single().FechaInicio = ahora.AddMinutes(-1);
        db.Cuentas.AddRange(
            new Cuenta { Id = 2, Nombre = "Activa", CorreoContacto = "activa@example.invalid" },
            new Cuenta { Id = 3, Nombre = "Vencida", CorreoContacto = "vencida@example.invalid" },
            new Cuenta { Id = 4, Nombre = "Futura", CorreoContacto = "futura@example.invalid" });
        db.Suscripciones.AddRange(
            new Suscripcion { CuentaId = 2, PlanId = 2, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-10), FechaFin = ahora.AddDays(20) },
            new Suscripcion { CuentaId = 3, PlanId = 2, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(-40), FechaFin = ahora.AddDays(-10) },
            new Suscripcion { CuentaId = 4, PlanId = 2, Estado = EstadoSuscripcion.Activa, FechaInicio = ahora.AddDays(1), FechaFin = ahora.AddDays(31) });
        db.Set<PeriodoContratado>().AddRange(
            new PeriodoContratado { CuentaId = 2, SuscripcionId = 2, CodigoPlan = "BASE", NombrePlan = "Base", Moneda = "PEN", Importe = 35, Inicio = ahora.AddDays(-1), Fin = ahora.AddDays(29) },
            new PeriodoContratado { CuentaId = 4, SuscripcionId = 4, CodigoPlan = "BASE", NombrePlan = "Base", Moneda = "PEN", Importe = 60, Inicio = ahora.AddDays(1), Fin = ahora.AddDays(31) });
        await db.SaveChangesAsync();
        var audit = new AuditoriaFalsa();
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        var panel = new PanelPlataformaService(new PanelPlataformaRepository(db), new UsuariosRepository(db), audit, new RelojFijo(new DateTimeOffset(ahora)), new AplicacionPagosRepository(db));

        var resumen = await panel.ObtenerAsync(propietario);
        var futuro = await new SuscripcionesRepository(db, new RelojFijo(new DateTimeOffset(ahora))).VigenteAsync(4);
        var vencidas = await panel.ListarCuentasAsync(propietario, null, EstadoCuentaPlataforma.Vencida, null, 1, 20);
        var proximas = await panel.ListarCuentasAsync(propietario, null, null, 25, 1, 20);
        var busqueda = await panel.ListarCuentasAsync(propietario, "futura@", null, null, 1, 20);
        var filtrosInvalidos = await panel.ListarCuentasAsync(propietario, null, null, 366, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resumen.Valor.CuentasActivas, Is.EqualTo(4));
            Assert.That(resumen.Valor.EnPrueba, Is.EqualTo(1));
            Assert.That(resumen.Valor.PlanesActivos, Is.EqualTo(1));
            Assert.That(resumen.Valor.Vencidas, Is.EqualTo(1));
            Assert.That(resumen.Valor.SinSuscripcion, Is.EqualTo(1));
            Assert.That(resumen.Valor.PeriodosAplicadosMes, Is.EqualTo(1));
            Assert.That(resumen.Valor.ImportePeriodosAplicadosMes, Is.EqualTo(35m));
            Assert.That(futuro, Is.Null);
            Assert.That(vencidas.Valor.Items.Single().Nombre, Is.EqualTo("Vencida"));
            Assert.That(proximas.Valor.Items.Single().Nombre, Is.EqualTo("Activa"));
            Assert.That(busqueda.Valor.Items.Single().Estado, Is.EqualTo(EstadoCuentaPlataforma.SinSuscripcion));
            Assert.That(filtrosInvalidos.Exito, Is.False);
            Assert.That(audit.Registros.Count(x => x.Accion == "plataforma.cuentas.listar"), Is.EqualTo(3));
            Assert.That(audit.Registros.Count(x => x.Accion == "plataforma.panel.consultar"), Is.EqualTo(1));
        }
    }

    /// <summary>El historial administrativo se pagina por cuenta y requiere un operador con MFA.</summary>
    [Test]
    public async Task Historial_de_periodos_se_limita_a_la_cuenta_y_se_audita()
    {
        await using var db = CrearContexto();
        var operador = PrepararDatos(db);
        var cuenta = db.Cuentas.Local.Single();
        var otra = new Cuenta { Id = 2, Nombre = "Otra", CorreoContacto = "otra@example.invalid" };
        db.Cuentas.Add(otra);
        var ahora = DateTime.UtcNow;
        db.Set<PeriodoContratado>().AddRange(
            new PeriodoContratado { CuentaId = cuenta.Id, SuscripcionId = 1, CodigoPlan = "BASICO", NombrePlan = "Básico", Moneda = "PEN", Inicio = ahora.AddMonths(-1), Fin = ahora, Importe = 35 },
            new PeriodoContratado { CuentaId = cuenta.Id, SuscripcionId = 2, CodigoPlan = "PRO", NombrePlan = "Pro", Moneda = "PEN", Inicio = ahora, Fin = ahora.AddMonths(1), Importe = 60 },
            new PeriodoContratado { CuentaId = otra.Id, SuscripcionId = 3, CodigoPlan = "OTRO", NombrePlan = "Otro", Moneda = "PEN", Inicio = ahora, Fin = ahora.AddMonths(1), Importe = 99 });
        await db.SaveChangesAsync();
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();
        var auditoria = new AuditoriaFalsa();
        var panel = new PanelPlataformaService(new PanelPlataformaRepository(db), new UsuariosRepository(db), auditoria, TimeProvider.System, new AplicacionPagosRepository(db));

        var pagos = await panel.ListarPagosCuentaAsync(operador, cuenta.IdPublico, 1, 20);
        var pagosInexistentes = await panel.ListarPagosCuentaAsync(operador, Guid.NewGuid(), 1, 20);
        var primera = await panel.ListarPeriodosCuentaAsync(operador, cuenta.IdPublico, 1, 1);
        var segunda = await panel.ListarPeriodosCuentaAsync(operador, cuenta.IdPublico, 2, 1);
        var inexistente = await panel.ListarPeriodosCuentaAsync(operador, Guid.NewGuid(), 1, 20);
        var invalida = await panel.ListarPeriodosCuentaAsync(operador, cuenta.IdPublico, 0, 20);
        (await db.Usuarios.SingleAsync()).MfaHabilitado = false;
        await db.SaveChangesAsync();
        var denegada = await panel.ListarPeriodosCuentaAsync(operador, cuenta.IdPublico, 1, 20);
        var pagosDenegados = await panel.ListarPagosCuentaAsync(operador, cuenta.IdPublico, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagos.Exito, Is.True);
            Assert.That(pagos.Valor.Items, Is.Empty);
            Assert.That(pagosInexistentes.Exito, Is.False);
            Assert.That(pagosDenegados.Exito, Is.False);
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.cuentas.pagos.listar"), Is.EqualTo(2));
            Assert.That(primera.Exito, Is.True);
            Assert.That(primera.Valor.Items.Single().CodigoPlan, Is.EqualTo("PRO"));
            Assert.That(segunda.Valor.Items.Single().CodigoPlan, Is.EqualTo("BASICO"));
            Assert.That(inexistente.Exito, Is.False);
            Assert.That(invalida.Exito, Is.False);
            Assert.That(denegada.Exito, Is.False);
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.cuentas.periodos.listar"), Is.EqualTo(3));
        }
    }

    /// <summary>La inicialización es única y la asignación exige otro usuario con MFA.</summary>
    [Test]
    public async Task Administracion_de_permisos_impide_autoasignacion_y_revoca_al_instante()
    {
        await using var db = CrearContexto();
        var administrador = PrepararDatos(db);
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        await db.SaveChangesAsync();
        (await db.Usuarios.SingleAsync(x => x.Id == 1)).MfaHabilitado = true;
        await db.SaveChangesAsync();
        var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
        var repo = new PermisosPlataformaRepository(db);
        var servicio = new PermisosPlataformaService(repo, TimeProvider.System);

        var inicial = await servicio.InicializarAsync(administrador, "TICKET-1", "operaciones");
        var repetida = await servicio.InicializarAsync(operador, "TICKET-2", "operaciones");
        var auto = await servicio.CambiarAsync(administrador, administrador, new SolicitudPermisoPlataforma(PermisosPlataforma.PagosResolver, true, null, "No permitido"));
        var concedido = await servicio.CambiarAsync(administrador, operador, new SolicitudPermisoPlataforma(PermisosPlataforma.PagosConsultar, true, null, "Atención de pagos"));
        var antes = await repo.ListarVigentesAsync(operador, DateTime.UtcNow);
        var revocado = await servicio.CambiarAsync(administrador, operador, new SolicitudPermisoPlataforma(PermisosPlataforma.PagosConsultar, false, null, "Fin de funciones"));
        var despues = await repo.ListarVigentesAsync(operador, DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(inicial.Exito, Is.True);
            Assert.That(repetida.Exito, Is.False);
            Assert.That(auto.Exito, Is.False);
            Assert.That(concedido.Exito, Is.True);
            Assert.That(antes, Contains.Item(PermisosPlataforma.PagosConsultar));
            Assert.That(revocado.Exito, Is.True);
            Assert.That(despues, Is.Empty);
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion.StartsWith("plataforma.permisos.")), Is.EqualTo(3));
        }
    }

    /// <summary>La asignación no utiliza una hora obsoleta para aceptar permisos vencidos.</summary>
    [Test]
    public async Task Administracion_de_permisos_rechaza_vigencia_expirada_al_guardar()
    {
        await using var db = CrearContexto();
        var actor = PrepararDatos(db);
        await db.SaveChangesAsync();
        var instante = DateTime.UtcNow;
        var usuario = await db.Usuarios.SingleAsync();
        usuario.MfaHabilitado = true;
        var destinatario = new Usuario { Id = 2, Activo = true, MfaHabilitado = true, Correo = "destinatario@example.invalid", Nombres = "Destino", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio" };
        db.Usuarios.Add(destinatario);
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = usuario.Id, Codigo = PermisosPlataforma.PermisosAdministrar, ExpiraEl = instante.AddSeconds(-1) });
        await db.SaveChangesAsync();
        var repo = new PermisosPlataformaRepository(db, null, new RelojFijo(new DateTimeOffset(instante)));

        var autorizado = await repo.CambiarAsync(actor, destinatario.IdPublico, PermisosPlataforma.PagosResolver, true, null, "Prueba", instante.AddMinutes(-1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(autorizado, Is.False);
            Assert.That(await db.Set<PermisoPlataformaUsuario>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.permisos.conceder"), Is.Zero);
        }
    }

    /// <summary>Los permisos de plataforma requieren persona activa, MFA y asignación vigente.</summary>
    [Test]
    public async Task Permisos_de_plataforma_exigen_usuario_activo_mfa_y_vigencia()
    {
        await using var db = CrearContexto();
        var id = PrepararDatos(db);
        await db.SaveChangesAsync();
        var usuario = await db.Usuarios.SingleAsync();
        var ahora = DateTime.UtcNow;
        db.Set<PermisoPlataformaUsuario>().AddRange(
            new PermisoPlataformaUsuario { UsuarioId = usuario.Id, Codigo = PermisosPlataforma.PagosConsultar, ExpiraEl = ahora.AddMinutes(1) },
            new PermisoPlataformaUsuario { UsuarioId = usuario.Id, Codigo = PermisosPlataforma.PagosResolver, ExpiraEl = ahora });
        await db.SaveChangesAsync();
        var repositorio = new PermisosPlataformaRepository(db);

        var sinMfa = await repositorio.ListarVigentesAsync(id, ahora);
        usuario.MfaHabilitado = true;
        await db.SaveChangesAsync();
        var vigente = await repositorio.ListarVigentesAsync(id, ahora);
        usuario.Activo = false;
        await db.SaveChangesAsync();
        var inactivo = await repositorio.ListarVigentesAsync(id, ahora);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinMfa, Is.Empty);
            Assert.That(vigente, Is.EqualTo([PermisosPlataforma.PagosConsultar]));
            Assert.That(inactivo, Is.Empty);
        }
    }

    /// <summary>Un cambio sin importe no crea un pago y solo se aplica una vez.</summary>
    [Test]
    public async Task Cambio_sin_cobro_requiere_aceptacion_y_es_idempotente()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = DateTime.UtcNow.AddDays(-30);
        var fin = DateTime.UtcNow.AddSeconds(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        (await db.Planes.SingleAsync(x => x.Codigo == "BASICO")).PrecioMensual = 60;
        await db.SaveChangesAsync();
        var servicio = CrearServicioOrdenes(db);
        var orden = await servicio.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, false, 0, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(orden.Exito, Is.True);
            Assert.That((await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Valor.IdPublico)).Exito, Is.False);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Valor.IdPublico, new SolicitudAceptacionCambio(true, orden.Valor))).Exito, Is.True);
        }

        var primera = await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Valor.IdPublico);
        var repetida = await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Valor.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(repetida.Exito, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.OrdenCambioSinCobroId != null), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cambio.sin-cobro"), Is.EqualTo(1));
        }
        var historial = await servicio.ListarAsync(1, propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(historial.Valor.Items.Single().Inicio, Is.EqualTo(orden.Valor.InicioPropuesto));
            Assert.That(historial.Valor.Items.Single().PagoVerificado, Is.False);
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
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud)).Exito, Is.False);
            Assert.That(pasarela.Llamadas, Is.Zero);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Valor.IdPublico, new SolicitudAceptacionCambio(true, orden.Valor))).Exito, Is.True);
        }

        var primera = await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);
        var repetida = await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(repetida.Exito, Is.True);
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
        Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Valor.IdPublico, new SolicitudAceptacionCambio(true, orden.Valor))).Exito, Is.True);
        var pasarela = new PasarelaFalsa { EstadoConsulta = "pending" };
        var checkout = CrearCheckout(db, pasarela);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor))).Exito, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico)).Exito, Is.False);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
        pasarela.EstadoConsulta = "paid";
        var confirmado = await checkout.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);
        var repetido = await checkout.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmado.Exito, Is.True);
            Assert.That(confirmado.Valor.PendienteAplicacion, Is.False);
            Assert.That(confirmado.Valor.Inicio, Is.EqualTo(fin));
            Assert.That(repetido.Valor.IdPublico, Is.EqualTo(confirmado.Valor.IdPublico));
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
        Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Valor.IdPublico, new SolicitudAceptacionCambio(true, orden.Valor))).Exito, Is.True);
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

    /// <summary>La orden de cambio conserva la cotización y no altera ni cobra la suscripción.</summary>
    [Test]
    public async Task Orden_de_cambio_es_idempotente_y_no_activa_el_plan()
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
        var solicitud = new SolicitudOrdenCambio("BASICO", CicloFacturacion.Anual, true, 390, Guid.NewGuid());

        var primera = await servicio.CrearCambioAsync(1, propietario, solicitud);
        var repetida = await servicio.CrearCambioAsync(1, propietario, solicitud);
        var distinta = await servicio.CrearCambioAsync(1, propietario, solicitud with { AlFinalizar = false });
        var ajena = await servicio.CrearCambioAsync(1, Guid.NewGuid(), solicitud with { ClaveIdempotencia = Guid.NewGuid() });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Exito, Is.True);
            Assert.That(repetida.Valor.IdPublico, Is.EqualTo(primera.Valor.IdPublico));
            Assert.That(primera.Valor.InicioPropuesto, Is.EqualTo(fin));
            Assert.That(primera.Valor.CotizacionVenceEl, Is.GreaterThan(DateTime.UtcNow));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Valor.CotizacionVenceEl, Is.LessThanOrEqualTo(fin));
            Assert.That(distinta.Exito, Is.False);
            Assert.That(ajena.Exito, Is.False);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).PeriodoOrigenId, Is.EqualTo(actual.PeriodoContratado.Id));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }

        var sinAceptar = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Valor.IdPublico, Confirmar(primera.Valor));
        Assert.That(sinAceptar.Exito, Is.False);
        var alterada = await servicio.AceptarCambioAsync(1, propietario, primera.Valor.IdPublico, new SolicitudAceptacionCambio(true, primera.Valor with { Importe = 1 }));
        var ajenaAceptacion = await servicio.AceptarCambioAsync(1, Guid.NewGuid(), primera.Valor.IdPublico, new SolicitudAceptacionCambio(true, primera.Valor));
        var aceptada = await servicio.AceptarCambioAsync(1, propietario, primera.Valor.IdPublico, new SolicitudAceptacionCambio(true, primera.Valor));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(alterada.Exito, Is.False);
            Assert.That(ajenaAceptacion.Exito, Is.False);
            Assert.That(aceptada.Exito, Is.True);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).CambioAceptadoPor, Is.EqualTo(propietario));
        }

        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Valor.IdPublico, Confirmar(primera.Valor));
        var cargo = await CrearCargos(db, new PasarelaCargosFalsa()).CrearAsync(1, propietario, primera.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(primera.Valor).Condiciones });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(checkout.Exito, Is.True);
            Assert.That(cargo.Exito, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.EqualTo(1));
        }

        var finCercano = DateTime.UtcNow.AddMinutes(2);
        actual.FechaFin = finCercano;
        actual.PeriodoContratado.Fin = finCercano;
        await db.SaveChangesAsync();
        var cercana = await servicio.CrearCambioAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cercana.Exito, Is.True);
            Assert.That(cercana.Valor.CotizacionVenceEl, Is.EqualTo(finCercano));
        }
        var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
        plan.PrecioAnual++;
        await db.SaveChangesAsync();
        var precioCambiado = await servicio.AceptarCambioAsync(1, propietario, cercana.Valor.IdPublico, new SolicitudAceptacionCambio(true, cercana.Valor));
        Assert.That(precioCambiado.Exito, Is.False);
        plan.PrecioAnual--;
        var vencimiento = DateTime.UtcNow.AddMinutes(-1);
        (await db.Set<OrdenContratacion>().SingleAsync(x => x.IdPublico == cercana.Valor.IdPublico)).CotizacionVenceEl = vencimiento;
        await db.SaveChangesAsync();
        var vencida = await servicio.AceptarCambioAsync(1, propietario, cercana.Valor.IdPublico, new SolicitudAceptacionCambio(true, cercana.Valor with { CotizacionVenceEl = vencimiento }));
        Assert.That(vencida.Exito, Is.False);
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
        Assert.That((await cupones.CrearAsync(propietario, new SolicitudCuponPromocional("TRESMESES", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASICO", (await db.Cuentas.SingleAsync()).IdPublico))).Exito, Is.True);
        var ordenes = CrearServicioOrdenes(db);
        var reserva = await ordenes.CrearConCuponAsync(1, propietario, new SolicitudOrdenCupon("BASICO", CicloFacturacion.Mensual, "TRESMESES", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reserva.Exito, Is.True);
        var datos = reserva.Valor;
        var condiciones = Confirmar(datos.Orden).Condiciones with { Cupon = new CondicionesCupon(datos.CodigoCupon, datos.Porcentaje, datos.PrecioBase, datos.Descuento, datos.DuracionDias, datos.DuracionMeses, datos.ReservaVenceEl) };
        var checkout = CrearCheckout(db, new PasarelaFalsa());
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepararAsync(1, propietario, datos.Orden.IdPublico, new SolicitudCheckout("+51999999999", true, condiciones))).Exito, Is.True);
            Assert.That((await checkout.VerificarPagoAsync(1, propietario, datos.Orden.IdPublico)).Exito, Is.True);
        }
        var cambios = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db));
        var simulador = new CotizacionRenovacionPromocionalService(cambios, new SeguridadRepository(db), new SuscripcionesRepository(db), new CuponesRepository(db));
        var solicitud = new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true);

        var resultado = await simulador.ConsultarAsync(1, propietario, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.True);
            Assert.That(resultado.Valor.Descuento, Is.EqualTo(3.90m));
            Assert.That(resultado.Valor.Total, Is.EqualTo(35.10m));
        }
        var cotizacion = await cambios.ConsultarAsync(1, propietario, solicitud);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cotizacion.Valor.DescuentoPromocional, Is.EqualTo(3.90m));
            Assert.That(cotizacion.Valor.CreditoNoConsumido, Is.Zero);
            Assert.That(cotizacion.Valor.ImporteReferencial, Is.EqualTo(35.10m));
            Assert.That((await simulador.ConsultarAsync(1, Guid.NewGuid(), solicitud)).Exito, Is.False);
            Assert.That((await simulador.ConsultarAsync(1, propietario, solicitud with { Ciclo = CicloFacturacion.Anual })).Exito, Is.False);
        }
        var ordenPrecioCompleto = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 39, Guid.NewGuid()));
        Assert.That(ordenPrecioCompleto.Exito, Is.False);
        var ordenPromocional = await ordenes.CrearCambioAsync(1, propietario, new SolicitudOrdenCambio("BASICO", CicloFacturacion.Mensual, true, 35.10m, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordenPromocional.Exito, Is.True);
            Assert.That(ordenPromocional.Valor.DescuentoPromocional, Is.EqualTo(3.90m));
            Assert.That((await ordenes.AceptarCambioAsync(1, propietario, ordenPromocional.Valor.IdPublico, new SolicitudAceptacionCambio(true, ordenPromocional.Valor))).Exito, Is.True);
        }
        if (medio == "checkout")
        {
            var checkoutRenovacion = CrearCheckout(db, new PasarelaFalsa { Referencia = "ord_test_renovacion" });
            Assert.That((await checkoutRenovacion.PrepararAsync(1, propietario, ordenPromocional.Valor.IdPublico, Confirmar(ordenPromocional.Valor))).Exito, Is.True);
            var pagoRenovacion = await checkoutRenovacion.VerificarPagoAsync(1, propietario, ordenPromocional.Valor.IdPublico);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pagoRenovacion.Exito, Is.True);
                Assert.That(pagoRenovacion.Valor.PendienteAplicacion, Is.False);
            }
        }
        else if (medio == "cargo")
        {
            var cargo = await CrearCargos(db, new PasarelaCargosFalsa()).CrearAsync(1, propietario, ordenPromocional.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(ordenPromocional.Valor).Condiciones });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cargo.Exito, Is.True);
                Assert.That(cargo.Valor.Pago.PendienteAplicacion, Is.False);
            }
        }
        else
        {
            var almacenamiento = new AlmacenVouchersFalso();
            var repo = new VouchersTransferenciaRepository(db, almacenamiento);
            var recepcion = new VouchersTransferenciaService(new EmpresasRepository(db), new SeguridadRepository(db), new IntentosPagoRepository(db), repo, new CuponesRepository(db), CrearServicio(db), ordenes, new AnalizadorFalso(), new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024 }, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
            var voucher = await recepcion.RegistrarAsync(1, propietario, ordenPromocional.Valor.IdPublico, DestinoPrueba, true, Confirmar(ordenPromocional.Valor).Condiciones, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
            Assert.That(voucher.Exito, Is.True);
            var revision = new RevisionVouchersService(repo, new UsuariosRepository(db), almacenamiento, new AuditoriaFalsa(), new EntidadesFinancierasRepository(db, new ClienteSinSolicitud()), TimeProvider.System);
            var operador = (await db.Usuarios.SingleAsync(x => x.Id == 2)).IdPublico;
            Assert.That((await revision.ResolverAsync(operador, voucher.Valor.IdPublico, new SolicitudResolucionVoucher(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m))).Exito, Is.True);
        }
        Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(2));
        var nuevoPeriodo = await db.Set<PeriodoContratado>().OrderByDescending(x => x.Inicio).FirstAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nuevoPeriodo.ValorParaCredito, Is.EqualTo(35.10m));
            Assert.That(nuevoPeriodo.PrecioReferenciaCiclo, Is.EqualTo(39m));
        }
    }

    /// <summary>Un período promocional gratuito se puede renovar sin generar crédito ficticio.</summary>
    [Test]
    public async Task Periodo_gratuito_permite_cotizar_renovacion_y_mejora_sin_credito()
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
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "PROMO", NombrePlan = "Promocional", Ciclo = CicloFacturacion.Mensual, Importe = 0, ValorParaCredito = 0, PrecioReferenciaCiclo = 30, Moneda = "PEN", Inicio = inicio, Fin = fin };
        await db.SaveChangesAsync();
        var servicio = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new RelojFijo(new DateTimeOffset(inicio.AddDays(15))), new CuponesRepository(db));

        var renovacion = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true));
        var mejora = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovacion.Exito, Is.True);
            Assert.That(renovacion.Valor.ImporteReferencial, Is.EqualTo(39));
            Assert.That(mejora.Exito, Is.True);
            Assert.That(mejora.Valor.CreditoNoConsumido, Is.Zero);
            Assert.That(mejora.Valor.ImporteReferencial, Is.EqualTo(19.50m));
        }
    }

    /// <summary>Una mejora posterior conserva el valor proveniente del crédito y del abono anterior.</summary>
    [Test]
    public async Task Mejora_sucesiva_utiliza_valor_acreditable_y_precio_de_ciclo()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = inicio.AddDays(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 12.5m, ValorParaCredito = 30m, PrecioReferenciaCiclo = 60m, Moneda = "PEN", Inicio = inicio, Fin = fin };
        var destino = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
        destino.PrecioMensual = 90;
        await db.SaveChangesAsync();
        var servicio = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new RelojFijo(new DateTimeOffset(inicio.AddDays(15))), new CuponesRepository(db));

        var cotizacion = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cotizacion.Exito, Is.True);
            Assert.That(cotizacion.Valor.CreditoNoConsumido, Is.EqualTo(15m));
            Assert.That(cotizacion.Valor.CostoProporcional, Is.EqualTo(45m));
            Assert.That(cotizacion.Valor.ImporteReferencial, Is.EqualTo(30m));
        }

        actual.PeriodoContratado.ValorParaCredito = 100m;
        await db.SaveChangesAsync();
        var excedente = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(excedente.Exito, Is.False);
            Assert.That(excedente.Mensaje, Does.Contain("crédito"));
        }

        destino.PrecioMensual = 50;
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false))).Exito, Is.False);
    }

    /// <summary>La simulación diferencia una mejora proporcional de un cambio al final sin alterar el plan.</summary>
    [Test]
    public async Task Simula_cambio_de_plan_sin_crear_una_orden()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var inicio = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = inicio.AddDays(30);
        var actual = await db.Suscripciones.SingleAsync();
        actual.Estado = EstadoSuscripcion.Activa;
        actual.FechaInicio = inicio;
        actual.FechaFin = fin;
        actual.PeriodoContratado = new PeriodoContratado { CuentaId = 1, CodigoPlan = "ANTERIOR", NombrePlan = "Anterior", Ciclo = CicloFacturacion.Mensual, Importe = 35, Moneda = "PEN", Inicio = inicio, Fin = fin };
        (await db.Planes.SingleAsync(x => x.Codigo == "BASICO")).PrecioMensual = 60;
        await db.SaveChangesAsync();
        var servicio = new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new RelojFijo(new DateTimeOffset(inicio.AddDays(15))), new CuponesRepository(db));

        var inmediata = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        var alFinal = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Anual, true));
        var cambioCiclo = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Anual, false));
        var ajena = await servicio.ConsultarAsync(1, Guid.NewGuid(), new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));

        var planDestino = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
        planDestino.MaxEmpresas = 5;
        await db.SaveChangesAsync();
        var reduceIlimitado = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        actual.PeriodoContratado.MaxEmpresas = 3;
        actual.PeriodoContratado.PermiteApi = true;
        await db.SaveChangesAsync();
        var pierdeApi = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        var reduccionProgramada = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, true));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(inmediata.Exito, Is.True);
            Assert.That(inmediata.Valor.CreditoNoConsumido, Is.EqualTo(17.50m));
            Assert.That(inmediata.Valor.CostoProporcional, Is.EqualTo(30m));
            Assert.That(inmediata.Valor.ImporteReferencial, Is.EqualTo(12.50m));
            Assert.That(inmediata.Valor.FinPropuesto, Is.EqualTo(fin));
            Assert.That(alFinal.Valor.InicioPropuesto, Is.EqualTo(fin));
            Assert.That(alFinal.Valor.ImporteReferencial, Is.EqualTo(390m));
            Assert.That(cambioCiclo.Exito, Is.False);
            Assert.That(ajena.Exito, Is.False);
            Assert.That(reduceIlimitado.Exito, Is.False);
            Assert.That(pierdeApi.Exito, Is.False);
            Assert.That(reduccionProgramada.Exito, Is.True);
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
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
        await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        await checkout.VerificarPagoAsync(1, propietario, orden.Valor.IdPublico);

        var listado = await CrearServicioOrdenes(db).ListarAsync(1, propietario, 1, 20);
        var ajeno = await CrearServicioOrdenes(db).ListarAsync(1, Guid.NewGuid(), 1, 20);
        var invalido = await CrearServicioOrdenes(db).ListarAsync(1, propietario, int.MaxValue, 100);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Exito, Is.True);
            Assert.That(listado.Valor.Total, Is.EqualTo(1));
            Assert.That(listado.Valor.Items.Single().Orden.IdPublico, Is.EqualTo(orden.Valor.IdPublico));
            Assert.That(listado.Valor.Items.Single().PagoVerificado, Is.True);
            Assert.That(listado.Valor.Items.Single().PendienteAplicacion, Is.False);
            Assert.That(ajeno.Exito, Is.False);
            Assert.That(invalido.Exito, Is.False);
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

        var primerIntento = await servicio.PrepararAsync(1, propietario, primera.Valor.IdPublico, Confirmar(primera.Valor));
        var segundoIntento = await servicio.PrepararAsync(1, propietario, segunda.Valor.IdPublico, Confirmar(segunda.Valor));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primerIntento.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(segundoIntento.Exito, Is.False);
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
        Assert.That((await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor))).Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
        var auditoria = new AuditoriaFalsa();
        var servicio = new ConciliacionAdministrativaService(new UsuariosRepository(db), new IntentosPagoRepository(db), auditoria, pasarela, new PasarelaCargosFalsa(), checkout, CrearCargos(db, new PasarelaCargosFalsa()), TimeProvider.System);

        var incorrecta = await servicio.ConciliarAsync(propietario, Guid.NewGuid(), new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        var referenciaIncorrecta = await servicio.ConciliarAsync(propietario, orden.Valor.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_otra", "Revisión"));
        var primera = await servicio.ConciliarAsync(propietario, orden.Valor.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        var repetida = await servicio.ConciliarAsync(propietario, orden.Valor.IdPublico, new SolicitudConciliacionAdministrativa("ord_test_123", "Revisión"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(incorrecta.Exito, Is.False);
            Assert.That(referenciaIncorrecta.Exito, Is.False);
            Assert.That(primera.Exito, Is.True);
            Assert.That(repetida.Exito, Is.True);
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.pagos.conciliar"), Is.EqualTo(3));
        }
    }

    /// <summary>El panel lista intentos pendientes solo para operadores con MFA y registra la consulta.</summary>
    [Test]
    public async Task Panel_lista_intento_ambiguo_sin_exponer_referencia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        Assert.That((await CrearCheckout(db, new PasarelaFalsa { Falla = true }).PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor))).Exito, Is.True);
        var auditoria = new AuditoriaFalsa();
        var panel = new PanelPlataformaService(new PanelPlataformaRepository(db), new UsuariosRepository(db), auditoria, TimeProvider.System, new AplicacionPagosRepository(db));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await panel.ListarIntentosPendientesAsync(propietario, 1, 20)).Exito, Is.False);
            Assert.That((await panel.ListarTarjetasPendientesAsync(propietario, 1, 20)).Exito, Is.False);
        }
        db.Set<TarjetaPago>().Add(new TarjetaPago { CuentaId = 1, Estado = EstadoTarjetaPago.ResultadoDesconocido, ClaveIdempotencia = Guid.NewGuid(), VersionCondiciones = "prueba" });
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();

        var listado = await panel.ListarIntentosPendientesAsync(propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Exito, Is.True);
            Assert.That(listado.Valor.Total, Is.EqualTo(1));
            Assert.That(listado.Valor.Items.Single().OrdenId, Is.EqualTo(orden.Valor.IdPublico));
            Assert.That(listado.Valor.Items.Single().Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(listado.Valor.Items.Single().TieneReferencia, Is.False);
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.pagos.intentos.listar"), Is.EqualTo(1));
            Assert.That((await panel.ListarIntentosPendientesAsync(propietario, 0, 20)).Exito, Is.False);
        }
        var tarjetas = await panel.ListarTarjetasPendientesAsync(propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tarjetas.Exito, Is.True);
            Assert.That(tarjetas.Valor.Total, Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.tarjetas.pendientes.listar"), Is.EqualTo(1));
            Assert.That((await panel.ListarTarjetasPendientesAsync(propietario, 0, 20)).Exito, Is.False);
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
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones };

        var ajeno = await servicio.CrearAsync(1, Guid.NewGuid(), orden.Valor.IdPublico, solicitud);
        var primero = await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);
        var otroMedio = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Exito, Is.False);
            Assert.That(primero.Valor.Pago.PendienteAplicacion, Is.False);
            Assert.That(repetido.Valor.Pago.IdPublico, Is.EqualTo(primero.Valor.Pago.IdPublico));
            Assert.That(pasarela.Llamadas, Is.EqualTo(1));
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(), Is.EqualTo(1));
            Assert.That(otroMedio.Exito, Is.False);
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
        var ordenId = orden.Valor.IdPublico;
        const string dispositivo = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones };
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
            Assert.That(primero.Valor.Estado, Is.EqualTo(EstadoIntentoPago.RequiereAutenticacion));
            Assert.That(primero.Valor.Pago, Is.Null);
            Assert.That(repetido.Valor.Estado, Is.EqualTo(EstadoIntentoPago.RequiereAutenticacion));
            Assert.That(otroToken.Exito, Is.False);
            Assert.That(otroDispositivo.Exito, Is.False);
            Assert.That(ajeno.Exito, Is.False);
            Assert.That(sinValores.Exito, Is.False);
            Assert.That(continuado.Valor.Pago, Is.Not.Null);
            Assert.That(otraVez.Valor.Pago.IdPublico, Is.EqualTo(continuado.Valor.Pago.IdPublico));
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

        await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
        var perdida = await servicio.ContinuarAutenticacionAsync(1, propietario, orden.Valor.IdPublico, autenticacion);
        var reintento = await servicio.ContinuarAutenticacionAsync(1, propietario, orden.Valor.IdPublico, autenticacion);

        await using var otraDb = CrearContexto();
        var otroPropietario = PrepararDatos(otraDb);
        await otraDb.SaveChangesAsync();
        var sinContrato = new PasarelaCargos3DSFalsa { ContratoConfigurado = false };
        var otroServicio = CrearCargos(otraDb, sinContrato);
        var otraOrden = await CrearServicioOrdenes(otraDb).CrearAsync(1, otroPropietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        var desafioSinContrato = await otroServicio.CrearAsync(1, otroPropietario, otraOrden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", DispositivoId = dispositivo, AceptaCondiciones = true, Condiciones = Confirmar(otraOrden.Valor).Condiciones });
        var continuacionDeshabilitada = await otroServicio.ContinuarAutenticacionAsync(1, otroPropietario, otraOrden.Valor.IdPublico, autenticacion);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(perdida.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(reintento.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(pasarela.Continuaciones, Is.EqualTo(1));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(desafioSinContrato.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(continuacionDeshabilitada.Exito, Is.False);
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
        var solicitud = new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones };

        var primero = await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);
        var repetido = await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, solicitud);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Valor.Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(repetido.Valor.Pago, Is.Null);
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
        await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
        var pasarelaOrdenes = new PasarelaFalsa();
        var procesador = new ProcesadorEventosPago(new EventoCargoFalso(), pasarelaOrdenes, CrearCheckout(db, pasarelaOrdenes), pasarelaCargos, cargos);

        var primero = await procesador.ProcesarAsync("evt_test_cargo");
        var repetido = await procesador.ProcesarAsync("evt_test_cargo");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero.Exito, Is.True);
            Assert.That(repetido.Exito, Is.True);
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
        await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
        var pasarelaOrdenes = new PasarelaFalsa();

        var resultado = await new ProcesadorEventosPago(new EventoCargoFalso(), pasarelaOrdenes, CrearCheckout(db, pasarelaOrdenes), pasarelaCargos, cargos).ProcesarAsync("evt_test_disputa");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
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
        await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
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
                Assert.That(cotizacion.Exito, Is.False);
                Assert.That(cotizacion.Mensaje, Does.Contain("devolución"));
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
        await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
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
            Assert.That(primera.Exito, Is.True);
            Assert.That(segunda.Exito, Is.True);
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).CentimosDevueltos, Is.EqualTo(devuelto));
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).RevisionRequerida, Is.True);
            Assert.That((await db.Set<PagoVerificado>().SingleAsync()).DisputaDetectada, Is.EqualTo(disputa));
            Assert.That((await db.Set<PeriodoContratado>().SingleAsync()).BloqueadoPorPago, Is.EqualTo(suspendido));
            Assert.That(estado.Valor.Estado, Is.EqualTo(suspendido ? EstadoSuscripcion.Suspendida : EstadoSuscripcion.Activa));
            Assert.That(emision.Exito, Is.EqualTo(!suspendido));
            Assert.That(panel.Suspendidas, Is.EqualTo(suspendido ? 1 : 0));
            Assert.That(total, Is.EqualTo(1));
            Assert.That(items.Single().CentimosDevueltos, Is.EqualTo(devuelto));
            Assert.That(historial.Valor.Items.Single().IncidenciaPago.ImporteDevuelto, Is.EqualTo(devuelto / 100m));
            Assert.That(historial.Valor.Items.Single().IncidenciaPago.DisputaDetectada, Is.EqualTo(disputa));
            Assert.That(historial.Valor.Items.Single().IncidenciaPago.RevisionRequerida, Is.True);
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
        await cargos.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });
        pasarela.ActualizarCargo(pasarela.Cargo with { Capturado = false });
        Assert.That((await cargos.ProcesarIncidenciaAsync(pasarela.Cargo)).Exito, Is.True);

        var detalle = await cargos.ConsultarAsync(1, propietario, orden.Valor.IdPublico);
        var historial = await CrearServicioOrdenes(db).ListarAsync(1, propietario, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(detalle.Valor.Pago.ReversionDetectada, Is.True);
            Assert.That(detalle.Valor.Pago.RevisionRequerida, Is.True);
            Assert.That(historial.Valor.Items.Single().IncidenciaPago.ReversionDetectada, Is.True);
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

        var resultado = await servicio.CrearAsync(1, propietario, orden.Valor.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(orden.Valor).Condiciones });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Valor.Pago, Is.Null);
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
        var registro = await db.Set<OrdenContratacion>().SingleAsync(x => x.IdPublico == orden.Valor.IdPublico);
        var repo = new IntentosPagoRepository(db);
        var intento = new IntentoPago { OrdenContratacionId = registro.Id, Estado = EstadoIntentoPago.Preparando, AceptadoPor = propietario, AceptadoEl = DateTime.UtcNow, ExpiraEl = DateTime.UtcNow.AddHours(1) };
        await repo.ReservarAsync(1, intento);
        var checkout = CrearCheckout(db, new PasarelaFalsa());

        var evento = await checkout.ProcesarOrdenConsultadaAsync(new OrdenPasarela("ord_test_123", 3900, "PEN", orden.Valor.IdPublico.ToString("N"), "pending"));
        var final = await repo.FinalizarPreparacionAsync(intento.Id, null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(evento.Exito, Is.True);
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
        await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var procesador = new ProcesadorEventosPago(pasarela, pasarela, checkout);

        var pendiente = await procesador.ProcesarAsync("evt_test_pendiente");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pendiente.Exito, Is.True);
            Assert.That(pendiente.Valor, Is.False);
            Assert.That((await db.Set<IntentoPago>().SingleAsync()).ReferenciaProveedor, Is.EqualTo("ord_test_123"));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
        }
        pasarela.EstadoConsulta = "paid";
        var pagado = await procesador.ProcesarAsync("evt_test_pagado");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagado.Exito, Is.True);
            Assert.That(pagado.Valor, Is.True);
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
        await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        var resultado = await new ProcesadorEventosPago(pasarela, pasarela, checkout).ProcesarAsync("evt_test_incorrecto");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Exito, Is.False);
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
        await checkout.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));
        var procesador = new ProcesadorEventosPago(pasarela, pasarela, checkout);

        var invalido = await procesador.ProcesarAsync("evt_live_ficticio");
        var primero = await procesador.ProcesarAsync("evt_test_ficticio");
        var repetido = await procesador.ProcesarAsync("evt_test_ficticio");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalido.Exito, Is.False);
            Assert.That(primero.Exito, Is.True);
            Assert.That(repetido.Exito, Is.True);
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
        await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, Confirmar(orden.Valor));

        var ajeno = await servicio.ConciliarAsync(1, Guid.NewGuid(), orden.Valor.IdPublico, new SolicitudConciliacionPago("ord_test_123"));
        var incorrecta = await servicio.ConciliarAsync(1, propietario, orden.Valor.IdPublico, new SolicitudConciliacionPago("ord_test_otra"));
        var primero = await servicio.ConciliarAsync(1, propietario, orden.Valor.IdPublico, new SolicitudConciliacionPago("ord_test_123"));
        var repetido = await servicio.ConciliarAsync(1, propietario, orden.Valor.IdPublico, new SolicitudConciliacionPago("ord_test_123"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajeno.Exito, Is.False);
            Assert.That(incorrecta.Exito, Is.False);
            Assert.That(primero.Exito, Is.True);
            Assert.That(repetido.Valor.IdPublico, Is.EqualTo(primero.Valor.IdPublico));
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
        var solicitud = Confirmar(orden.Valor);

        var noAceptada = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, solicitud with { AceptaCondiciones = false });
        var alterada = await servicio.PrepararAsync(1, propietario, orden.Valor.IdPublico, solicitud with { Condiciones = solicitud.Condiciones with { Importe = 1 } });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(noAceptada.Exito, Is.False);
            Assert.That(alterada.Exito, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.Zero);
        }
    }

    private static SolicitudCheckout Confirmar(OrdenContratacionDetalle orden)
    {
        return new SolicitudCheckout("+51999999999", true, new CondicionesCheckout(orden.CodigoPlan, orden.Ciclo, orden.Importe, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi));
    }

    private static AppDbContext CrearContexto()
    {
        var empresa = new EmpresaActual();
        empresa.Establecer(1);
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        return new AppDbContext(opciones, empresa);
    }

    private static Guid PrepararDatos(AppDbContext db)
    {
        db.Set<DestinoTransferencia>().Add(new DestinoTransferencia { IdPublico = DestinoPrueba, EntidadFinanciera = new EntidadFinanciera { Codigo = "BANCO-DESTINO", Nombre = "Banco de prueba" }, Entidad = "Banco de prueba", Titular = "Titular de prueba", Moneda = "PEN", NumeroCuenta = "123456789" });
        var usuario = new Usuario { Id = 1, Correo = "dueno@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio" };
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "dueno@example.invalid" };
        var prueba = new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", Descripcion = "Demo" };
        var basico = new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", Descripcion = "Plan", PrecioMensual = 39, PrecioAnual = 390 };
        db.Usuarios.Add(usuario);
        db.Cuentas.Add(cuenta);
        db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, CuentaId = 1, Usuario = usuario, UsuarioId = 1, EsPropietario = true });
        db.Empresas.Add(new Empresa { Id = 1, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Av. Prueba 123", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" });
        db.Planes.AddRange(prueba, basico);
        db.Suscripciones.Add(new Suscripcion { Cuenta = cuenta, CuentaId = 1, Plan = prueba, PlanId = 1, Estado = EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow, FinPrueba = DateTime.UtcNow.AddDays(30) });

        return usuario.IdPublico;
    }

    private static CotizacionPlanesService CrearServicio(AppDbContext db)
    {
        return new CotizacionPlanesService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System);
    }

    private static OrdenesContratacionService CrearServicioOrdenes(AppDbContext db)
    {
        return new OrdenesContratacionService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new OrdenesContratacionRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db)), new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }

    private static CheckoutService CrearCheckout(AppDbContext db, IPasarelaOrdenes pasarela)
    {
        return new CheckoutService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }

    private static CargosTokenizadosService CrearCargos(AppDbContext db, IPasarelaCargos pasarela)
    {
        return new CargosTokenizadosService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }
}