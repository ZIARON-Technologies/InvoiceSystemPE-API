using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>API keys, catálogo, panel y permisos de plataforma.</summary>
public sealed partial class CotizacionPlanesTests
{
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
            Assert.That(sinPermisos.Status, Is.False);
            Assert.That(creada.Status, Is.True);
            Assert.That(creada.Value.ApiKey.PermiteConsulta, Is.True);
            Assert.That(creada.Value.ApiKey.PermiteEmision, Is.False);
        }
        var almacenada = await db.ApiKeys.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(almacenada.HashClave, Is.Not.EqualTo(creada.Value.Clave));
            Assert.That(hasher.Verificar(almacenada.HashClave, creada.Value.Clave), Is.True);
        }
        var listado = await servicio.ListarAsync(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Status, Is.True);
            Assert.That(listado.Value.Single().PermiteConsulta, Is.True);
        }
        suscripcion.FechaFin = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.ListarAsync(1)).Status, Is.True);
            Assert.That((await servicio.CrearAsync(1, propietario, new SolicitudApiKey("Otra", AmbienteApiKey.Prueba, null, true, false))).Status, Is.False);
            Assert.That((await servicio.RevocarAsync(2, propietario, creada.Value.ApiKey.IdPublico)).Status, Is.False);
            Assert.That((await servicio.RevocarAsync(1, propietario, creada.Value.ApiKey.IdPublico)).Status, Is.True);
            Assert.That((await db.ApiKeys.SingleAsync()).Revocada, Is.True);
            Assert.That(await db.Auditorias.CountAsync(x => (x.Accion == "api-key.creada" || x.Accion == "api-key.revocada") && x.UsuarioId == 1 && x.Ip == "203.0.113.7"), Is.EqualTo(2));
        }

        (await db.Usuarios.SingleAsync()).Activo = false;
        await db.SaveChangesAsync();
        Assert.That((await servicio.RevocarAsync(1, propietario, creada.Value.ApiKey.IdPublico)).Status, Is.False);
    }

    /// <summary>El catálogo comercial exige MFA, conserva versiones y audita modificaciones.</summary>
    [Test]
    public async Task Catalogo_de_planes_valida_version_y_protege_el_plan_de_prueba()
    {
        await using var db = CrearContexto();
        var operadorId = PrepararDatos(db);
        await db.SaveChangesAsync();
        var operador = await db.Usuarios.SingleAsync();
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = operador.Id, Codigo = PermisosPlataforma.PagosConfigurar });
        await db.SaveChangesAsync();
        var servicio = new PlanesComercialesService(new PlanesComercialesRepository(db), new UsuariosRepository(db), TimeProvider.System);
        var cambios = new CambiosPlanComercial("Básico actualizado", "Para negocios", 45, 450, 1, 2, 1000, false, true, null);

        Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Status, Is.False);
        operador.MfaHabilitado = true;
        await db.SaveChangesAsync();
        var ordenAnterior = await CrearServicioOrdenes(db).CrearAsync(1, operadorId, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordenAnterior.Status, Is.True);
            Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Status, Is.True);
        }
        Assert.That((await servicio.ActualizarAsync(operadorId, "BASICO", cambios)).Status, Is.False);
        var pruebaConApi = new CambiosPlanComercial("Prueba", "Conoce el sistema", 0, 0, 3, 2, 100, true, true, null);
        Assert.That((await servicio.ActualizarAsync(operadorId, "PRUEBA", pruebaConApi)).Status, Is.False);
        var planes = (await servicio.ListarAsync()).Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(planes.Single(x => x.Codigo == "BASICO").PrecioMensual, Is.EqualTo(45));
            Assert.That(planes.Single(x => x.Codigo == "BASICO").Version, Is.Not.Null);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).Importe, Is.EqualTo(39));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.planes.actualizar"), Is.EqualTo(1));
        }

        var version = planes.Single(x => x.Codigo == "BASICO").Version;
        var duplicados = new CambiosBeneficiosPlan(version, ["Ventas", "ventas"]);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", duplicados)).Status, Is.False);
        var beneficios = new CambiosBeneficiosPlan(version, [" Facturas ", "Reportes"]);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", beneficios)).Status, Is.True);
        Assert.That((await servicio.ActualizarBeneficiosAsync(operadorId, "BASICO", beneficios)).Status, Is.False);
        var actualizado = (await servicio.ListarAsync()).Value.Single(x => x.Codigo == "BASICO");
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
        var actualizada = await servicio.ActualizarAsync(operador, creada.Value.IdPublico, new ActualizacionEntidadFinanciera("Entidad renovada", false));
        var listado = (await servicio.ListarAsync()).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creada.Status, Is.True);
            Assert.That(repetida.Status, Is.False);
            Assert.That(actualizada.Status, Is.True);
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
            Assert.That(resumen.Value.CuentasActivas, Is.EqualTo(4));
            Assert.That(resumen.Value.EnPrueba, Is.EqualTo(1));
            Assert.That(resumen.Value.PlanesActivos, Is.EqualTo(1));
            Assert.That(resumen.Value.Vencidas, Is.EqualTo(1));
            Assert.That(resumen.Value.SinSuscripcion, Is.EqualTo(1));
            Assert.That(resumen.Value.PeriodosAplicadosMes, Is.EqualTo(1));
            Assert.That(resumen.Value.ImportePeriodosAplicadosMes, Is.EqualTo(35m));
            Assert.That(futuro, Is.Null);
            Assert.That(vencidas.Value.Items.Single().Nombre, Is.EqualTo("Vencida"));
            Assert.That(proximas.Value.Items.Single().Nombre, Is.EqualTo("Activa"));
            Assert.That(busqueda.Value.Items.Single().Estado, Is.EqualTo(EstadoCuentaPlataforma.SinSuscripcion));
            Assert.That(filtrosInvalidos.Status, Is.False);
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
            Assert.That(pagos.Status, Is.True);
            Assert.That(pagos.Value.Items, Is.Empty);
            Assert.That(pagosInexistentes.Status, Is.False);
            Assert.That(pagosDenegados.Status, Is.False);
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.cuentas.pagos.listar"), Is.EqualTo(2));
            Assert.That(primera.Status, Is.True);
            Assert.That(primera.Value.Items.Single().CodigoPlan, Is.EqualTo("PRO"));
            Assert.That(segunda.Value.Items.Single().CodigoPlan, Is.EqualTo("BASICO"));
            Assert.That(inexistente.Status, Is.False);
            Assert.That(invalida.Status, Is.False);
            Assert.That(denegada.Status, Is.False);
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
            Assert.That(inicial.Status, Is.True);
            Assert.That(repetida.Status, Is.False);
            Assert.That(auto.Status, Is.False);
            Assert.That(concedido.Status, Is.True);
            Assert.That(antes, Contains.Item(PermisosPlataforma.PagosConsultar));
            Assert.That(revocado.Status, Is.True);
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

    /// <summary>El panel lista intentos pendientes solo para operadores con MFA y registra la consulta.</summary>
    [Test]
    public async Task Panel_lista_intento_ambiguo_sin_exponer_referencia()
    {
        await using var db = CrearContexto();
        var propietario = PrepararDatos(db);
        await db.SaveChangesAsync();
        var orden = await CrearServicioOrdenes(db).CrearAsync(1, propietario, new SolicitudOrdenContratacion("BASICO", CicloFacturacion.Mensual, 39, Guid.NewGuid()));
        Assert.That((await CrearCheckout(db, new PasarelaFalsa { Falla = true }).PrepararAsync(1, propietario, orden.Value.IdPublico, Confirmar(orden.Value))).Status, Is.True);
        var auditoria = new AuditoriaFalsa();
        var panel = new PanelPlataformaService(new PanelPlataformaRepository(db), new UsuariosRepository(db), auditoria, TimeProvider.System, new AplicacionPagosRepository(db));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await panel.ListarIntentosPendientesAsync(propietario, 1, 20)).Status, Is.False);
            Assert.That((await panel.ListarTarjetasPendientesAsync(propietario, 1, 20)).Status, Is.False);
        }
        db.Set<TarjetaPago>().Add(new TarjetaPago { CuentaId = 1, Estado = EstadoTarjetaPago.ResultadoDesconocido, ClaveIdempotencia = Guid.NewGuid(), VersionCondiciones = "prueba" });
        (await db.Usuarios.SingleAsync()).MfaHabilitado = true;
        await db.SaveChangesAsync();

        var listado = await panel.ListarIntentosPendientesAsync(propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(listado.Status, Is.True);
            Assert.That(listado.Value.Total, Is.EqualTo(1));
            Assert.That(listado.Value.Items.Single().OrdenId, Is.EqualTo(orden.Value.IdPublico));
            Assert.That(listado.Value.Items.Single().Estado, Is.EqualTo(EstadoIntentoPago.ResultadoDesconocido));
            Assert.That(listado.Value.Items.Single().TieneReferencia, Is.False);
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.pagos.intentos.listar"), Is.EqualTo(1));
            Assert.That((await panel.ListarIntentosPendientesAsync(propietario, 0, 20)).Status, Is.False);
        }
        var tarjetas = await panel.ListarTarjetasPendientesAsync(propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tarjetas.Status, Is.True);
            Assert.That(tarjetas.Value.Total, Is.EqualTo(1));
            Assert.That(auditoria.Registros.Count(x => x.Accion == "plataforma.tarjetas.pendientes.listar"), Is.EqualTo(1));
            Assert.That((await panel.ListarTarjetasPendientesAsync(propietario, 0, 20)).Status, Is.False);
        }
    }
}