using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Comprueba la vigencia y el cupo usando los repositorios de suscripción reales.</summary>
[TestFixture]
public sealed class SuscripcionesVigenciaTests
{
    private sealed class RelojVariable(DateTimeOffset valor) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return valor;
        }
    }

    /// <summary>El mes cambia a las cinco UTC, medianoche de Perú.</summary>
    [TestCase("2026-12-01T04:59:59Z", "2026-11-01T05:00:00Z", "2026-12-01T05:00:00Z")]
    [TestCase("2026-12-01T05:00:00Z", "2026-12-01T05:00:00Z", "2027-01-01T05:00:00Z")]
    public void Mes_de_cuota_respeta_medianoche_peruana(string instante, string inicio, string fin)
    {
        var reloj = new RelojVariable(DateTimeOffset.Parse(instante, System.Globalization.CultureInfo.InvariantCulture));
        var (desdeUtc, hastaUtc) = HoraPeru.MesActualUtc(reloj);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(desdeUtc, Is.EqualTo(DateTimeOffset.Parse(inicio, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime));
            Assert.That(hastaUtc, Is.EqualTo(DateTimeOffset.Parse(fin, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime));
        }
    }

    /// <summary>Una guía registrada también consume el cupo mensual de documentos de la cuenta.</summary>
    [Test]
    public async Task Guia_registrada_consume_cupo_mensual()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        await using var db = new AppDbContext(opciones, empresaActual);
        PrepararPlan(db, EstadoSuscripcion.Activa, Ahora.UtcDateTime.AddDays(1));
        db.Planes.Local.Single().MaxComprobantesMes = 1;
        db.GuiasRemision.Add(new GuiaRemision { EmpresaId = 1, FechaEmision = Ahora.UtcDateTime });
        await db.SaveChangesAsync();

        var instante = new DateTimeOffset((await db.GuiasRemision.SingleAsync()).CreadoEl, TimeSpan.Zero);
        var suscripcion = db.Suscripciones.Local.Single();
        suscripcion.FechaInicio = instante.UtcDateTime.AddDays(-1);
        suscripcion.FechaFin = instante.UtcDateTime.AddDays(1);
        await db.SaveChangesAsync();
        var reloj = new RelojVariable(instante);
        var servicio = new SuscripcionesService(new SuscripcionesRepository(db, reloj), new SeguridadRepository(db), reloj);
        Assert.That((await servicio.PuedeEmitirAsync(1)).Status, Is.False);
    }

    /// <summary>Un estado desconocido nunca habilita operaciones sujetas a suscripción.</summary>
    [Test]
    public async Task Estado_desconocido_no_habilita_operaciones()
    {
        await using var db = CrearContexto();
        PrepararPlan(db, (EstadoSuscripcion)250, Ahora.UtcDateTime.AddDays(1));
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.PuedeEmitirAsync(1)).Status, Is.False);
            Assert.That((await servicio.PuedeUsarApiAsync(1)).Status, Is.False);
            Assert.That((await servicio.PuedeCrearEmpresaAsync(1)).Status, Is.False);
            Assert.That((await servicio.PuedeAgregarUsuarioAsync(1, null)).Status, Is.False);
        }
        var (items, _) = await new PanelPlataformaRepository(db).ListarCuentasAsync(null, null, null, 1, 20, Ahora.UtcDateTime);
        Assert.That(items.Single().Estado, Is.EqualTo(EstadoCuentaPlataforma.Desconocida));
    }

    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return Ahora;
        }
    }

    /// <summary>El período de prueba nunca habilita integraciones aunque el catálogo esté mal configurado.</summary>
    [TestCase(EstadoSuscripcion.Prueba, false)]
    [TestCase(EstadoSuscripcion.Activa, true)]
    public async Task Acceso_api_respeta_la_prohibicion_del_plan_de_prueba(EstadoSuscripcion estado, bool permitido)
    {
        await using var db = CrearContexto();
        PrepararPlan(db, estado, Ahora.UtcDateTime.AddDays(1));
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.PuedeUsarApiAsync(1)).Status, Is.EqualTo(permitido));
            Assert.That((await servicio.ObtenerAsync(1)).Value.PermiteApi, Is.EqualTo(permitido));
        }
    }

    /// <summary>El cupo de prueba incluye documentos del mes anterior y no vuelve a cero al cambiar de mes.</summary>
    [Test]
    public async Task Limite_de_prueba_cuenta_documentos_de_todo_el_periodo()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var empresa = new EmpresaActual();
        empresa.Establecer(1);
        await using var db = new AppDbContext(opciones, empresa);
        PrepararPlan(db, EstadoSuscripcion.Prueba, Ahora.UtcDateTime.AddDays(1));
        db.GuiasRemision.Add(new GuiaRemision { EmpresaId = 1 });
        await db.SaveChangesAsync();
        var creado = (await db.GuiasRemision.SingleAsync()).CreadoEl;
        var siguienteMes = new DateTime(creado.Year, creado.Month, 1, 5, 0, 0, DateTimeKind.Utc).AddMonths(1).AddDays(1);
        var suscripcion = db.Suscripciones.Local.Single();
        suscripcion.FechaInicio = creado.AddDays(-1);
        suscripcion.FinPrueba = siguienteMes.AddDays(1);
        suscripcion.LimitePruebaComprobantes = 1;
        await db.SaveChangesAsync();
        var reloj = new RelojVariable(new DateTimeOffset(siguienteMes));
        var servicio = new SuscripcionesService(new SuscripcionesRepository(db, reloj), new SeguridadRepository(db), reloj);
        var estado = await servicio.ObtenerAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(estado.Value.ComprobantesMesUsados, Is.Zero);
            Assert.That(estado.Value.ComprobantesPruebaUsados, Is.EqualTo(1));
            Assert.That(estado.Value.LimitePruebaComprobantes, Is.EqualTo(1));
            Assert.That((await servicio.PuedeEmitirAsync(1)).Status, Is.False);
        }
    }

    /// <summary>Una prueba sin vencimiento no habilita operaciones ni aparece vigente en el panel.</summary>
    [Test]
    public async Task Prueba_sin_fecha_de_fin_no_concede_acceso_indefinido()
    {
        await using var db = CrearContexto();
        PrepararPlan(db, EstadoSuscripcion.Prueba, Ahora.UtcDateTime.AddDays(1));
        db.Suscripciones.Local.Single().FinPrueba = null;
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);
        var panel = new PanelPlataformaRepository(db);
        var (cuentas, _) = await panel.ListarCuentasAsync(null, null, null, 1, 20, Ahora.UtcDateTime);
        var resumen = await panel.ObtenerAsync(Ahora.UtcDateTime);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await servicio.ObtenerAsync(1)).Value.Estado, Is.EqualTo(EstadoSuscripcion.Vencida));
            Assert.That((await servicio.PuedeEmitirAsync(1)).Status, Is.False);
            Assert.That((await servicio.PuedeCrearEmpresaAsync(1)).Status, Is.False);
            Assert.That(cuentas.Single().Estado, Is.EqualTo(EstadoCuentaPlataforma.Vencida));
            Assert.That(resumen.EnPrueba, Is.Zero);
            Assert.That(resumen.Vencidas, Is.EqualTo(1));
        }
    }

    /// <summary>Una suscripción pagada deja de habilitar API y emisión al llegar su fecha de fin.</summary>
    [Test]
    public async Task Plan_pagado_vencido_impide_emitir_y_usar_api()
    {
        await using var db = CrearContexto();
        PrepararPlan(db, EstadoSuscripcion.Activa, Ahora.UtcDateTime);
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);

        var plan = await servicio.ObtenerAsync(1);
        var emision = await servicio.PuedeEmitirAsync(1);
        var api = await servicio.PuedeUsarApiAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(plan.Value.Estado, Is.EqualTo(EstadoSuscripcion.Vencida));
            Assert.That(emision.Status, Is.False);
            Assert.That(api.Status, Is.False);
        }
    }

    /// <summary>Compartir un cupo existente no permite añadir accesos cuando la suscripción venció.</summary>
    [Test]
    public async Task Usuario_que_ya_ocupa_cupo_no_elude_vencimiento()
    {
        await using var db = CrearContexto();
        PrepararPlan(db, EstadoSuscripcion.Prueba, Ahora.UtcDateTime);
        db.CuentasUsuarios.Add(new CuentaUsuario { CuentaId = 1, UsuarioId = 12 });
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);

        var resultado = await servicio.PuedeAgregarUsuarioAsync(1, 12);

        Assert.That(resultado.Status, Is.False);
    }

    /// <summary>Un usuario ya incluido puede recibir acceso adicional si el plan está vigente.</summary>
    [Test]
    public async Task Usuario_ya_incluido_puede_usar_otro_acceso_con_plan_vigente()
    {
        await using var db = CrearContexto();
        PrepararPlan(db, EstadoSuscripcion.Activa, Ahora.UtcDateTime.AddDays(1));
        db.CuentasUsuarios.Add(new CuentaUsuario { CuentaId = 1, UsuarioId = 12 });
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db);

        var incluido = await servicio.PuedeAgregarUsuarioAsync(1, 12);
        var nuevo = await servicio.PuedeAgregarUsuarioAsync(1, 13);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(incluido.Status, Is.True);
            Assert.That(nuevo.Status, Is.False);
        }
    }

    private static AppDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var empresa = new EmpresaActual();
        empresa.Establecer(1);

        return new AppDbContext(opciones, empresa);
    }

    private static void PrepararPlan(AppDbContext db, EstadoSuscripcion estado, DateTime fin)
    {
        db.Cuentas.Add(new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "prueba@example.invalid", Activo = true });
        var plan = new Plan { Id = 1, Codigo = "PRO", Nombre = "Pro", Descripcion = "Prueba", PermiteApi = true, MaxUsuarios = 1 };
        db.Planes.Add(plan);
        db.Empresas.Add(new Empresa { Id = 1, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Av. Prueba 123", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" });
        db.Suscripciones.Add(new Suscripcion { CuentaId = 1, PlanId = 1, Plan = plan, Estado = estado, FechaInicio = Ahora.UtcDateTime.AddDays(-30), FinPrueba = estado == EstadoSuscripcion.Prueba ? fin : null, FechaFin = estado == EstadoSuscripcion.Activa ? fin : null });
    }

    private static SuscripcionesService CrearServicio(AppDbContext db)
    {
        return new SuscripcionesService(new SuscripcionesRepository(db), new SeguridadRepository(db), new RelojFijo());
    }
}