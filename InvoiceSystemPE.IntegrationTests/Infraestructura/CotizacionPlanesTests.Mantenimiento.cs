using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Búsqueda de personas para permisos de plataforma, rehabilitación de períodos y reservas de cupón vencidas.</summary>
public sealed partial class CotizacionPlanesTests
{
    /// <summary>La búsqueda por correo normaliza el texto, muestra solo permisos vigentes y queda auditada.</summary>
    [Test]
    public async Task Busqueda_por_correo_muestra_permisos_vigentes_y_queda_auditada()
    {
        await using var db = CrearContexto();
        var administrador = PrepararDatos(db);
        db.Usuarios.Add(new Usuario { Id = 2, Correo = "operador@example.invalid", Nombres = "Operador", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", MfaHabilitado = true });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosConsultar });
        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = 2, Codigo = PermisosPlataforma.PagosResolver, ExpiraEl = DateTime.UtcNow.AddMinutes(-1) });
        await db.SaveChangesAsync();
        var servicio = new PermisosPlataformaService(new PermisosPlataformaRepository(db), TimeProvider.System);

        var encontrado = await servicio.BuscarAsync(administrador, new SolicitudBusquedaUsuarioPlataforma("  OPERADOR@example.invalid "));
        var inexistente = await servicio.BuscarAsync(administrador, new SolicitudBusquedaUsuarioPlataforma("nadie@example.invalid"));
        var invalido = await servicio.BuscarAsync(administrador, new SolicitudBusquedaUsuarioPlataforma("sin-arroba"));
        var asignados = await servicio.ListarAsignadosAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(encontrado.Status, Is.True);
            Assert.That(encontrado.Value.Nombre, Is.EqualTo("Operador Prueba"));
            Assert.That(encontrado.Value.Permisos.Select(x => x.Codigo), Is.EqualTo(new[] { PermisosPlataforma.PagosConsultar }));
            Assert.That(inexistente.HttpStatusCode, Is.EqualTo(404));
            Assert.That(invalido.HttpStatusCode, Is.EqualTo(400));
            Assert.That(asignados.Value.Single().Correo, Is.EqualTo("operador@example.invalid"));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.permisos.buscar"), Is.EqualTo(2));
        }
    }

    /// <summary>Solo se rehabilitan períodos vigentes bloqueados; una segunda vez ya no hay nada que rehabilitar.</summary>
    [Test]
    public async Task Rehabilitacion_levanta_solo_bloqueos_vigentes_y_queda_auditada()
    {
        await using var db = CrearContexto();
        PrepararDatos(db);
        db.Suscripciones.Add(new Suscripcion { Id = 2, CuentaId = 1, PlanId = 2, Estado = EstadoSuscripcion.Activa, FechaInicio = DateTime.UtcNow.AddDays(-40), FechaFin = DateTime.UtcNow.AddDays(-10) });
        db.Set<PeriodoContratado>().AddRange(
            new PeriodoContratado { Id = 1, CuentaId = 1, SuscripcionId = 1, CodigoPlan = "BASICO", NombrePlan = "Básico", Moneda = "PEN", Importe = 39, BloqueadoPorPago = true, Inicio = DateTime.UtcNow.AddDays(-5), Fin = DateTime.UtcNow.AddDays(25) },
            new PeriodoContratado { Id = 2, CuentaId = 1, SuscripcionId = 2, CodigoPlan = "BASICO", NombrePlan = "Básico", Moneda = "PEN", Importe = 39, BloqueadoPorPago = true, Inicio = DateTime.UtcNow.AddDays(-40), Fin = DateTime.UtcNow.AddDays(-10) });
        await db.SaveChangesAsync();
        var cuenta = (await db.Cuentas.SingleAsync()).IdPublico;
        var repositorio = new AplicacionPagosRepository(db);

        var primera = await repositorio.RehabilitarPeriodosAsync(cuenta, 1, "Disputa resuelta a favor", DateTime.UtcNow);
        var segunda = await repositorio.RehabilitarPeriodosAsync(cuenta, 1, "Repetida", DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera, Is.EqualTo(1));
            Assert.That(segunda, Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().Where(x => x.BloqueadoPorPago).Select(x => x.Id).ToListAsync(), Is.EqualTo(new long[] { 2 }));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "plataforma.periodos.rehabilitar"), Is.EqualTo(1));
        }
    }

    /// <summary>Las reservas vencidas sin pagos en curso se liberan; las que tienen un intento abierto se conservan.</summary>
    [Test]
    public async Task Reservas_vencidas_sin_pago_se_liberan()
    {
        await using var db = CrearContexto();
        PrepararDatos(db);
        var cupon = new CuponPromocional { Id = 1, Codigo = "BIENVENIDA", Porcentaje = 20, VigenteDesde = DateTime.UtcNow.AddDays(-10), MaxUsos = 1 };
        var libre = new OrdenContratacion { Id = 1, CuentaId = 1, PlanId = 2, CodigoPlan = "BASICO", NombrePlan = "Básico", Ciclo = "Mensual", Importe = 31.2m };
        var conIntento = new OrdenContratacion { Id = 2, CuentaId = 1, PlanId = 2, CodigoPlan = "BASICO", NombrePlan = "Básico", Ciclo = "Mensual", Importe = 31.2m };
        var vigente = new OrdenContratacion { Id = 3, CuentaId = 1, PlanId = 2, CodigoPlan = "BASICO", NombrePlan = "Básico", Ciclo = "Mensual", Importe = 31.2m };
        db.Set<CuponPromocional>().Add(cupon);
        db.Set<OrdenContratacion>().AddRange(libre, conIntento, vigente);
        db.Set<RedencionCupon>().AddRange(
            new RedencionCupon { Id = 1, Cupon = cupon, CuentaId = 1, Orden = libre, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = DateTime.UtcNow.AddHours(-2) },
            new RedencionCupon { Id = 2, Cupon = cupon, CuentaId = 1, Orden = conIntento, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = DateTime.UtcNow.AddHours(-2) },
            new RedencionCupon { Id = 3, Cupon = cupon, CuentaId = 1, Orden = vigente, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = DateTime.UtcNow.AddMinutes(-10) });
        db.Set<IntentoPago>().Add(new IntentoPago { OrdenContratacionId = 2, Estado = EstadoIntentoPago.Preparado, ExpiraEl = DateTime.UtcNow.AddHours(-2) });
        await db.SaveChangesAsync();

        var liberadas = await new ReservasCuponService(new CuponesRepository(db), TimeProvider.System).LiberarVencidasAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(liberadas, Is.EqualTo(1));
            Assert.That(await db.Set<RedencionCupon>().Where(x => x.Estado == EstadoRedencionCupon.Liberada).Select(x => x.Id).ToListAsync(), Is.EqualTo(new long[] { 1 }));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cupon.liberar-vencida"), Is.EqualTo(1));
        }
    }

    /// <summary>Las tendencias reparten altas, primeras contrataciones, vencimientos y cobros por mes de Perú.</summary>
    [Test]
    public async Task Tendencias_agrupan_por_mes_de_Peru()
    {
        await using var db = CrearContexto();
        PrepararDatos(db);
        var ahora = DateTime.UtcNow;
        db.Set<PeriodoContratado>().Add(new PeriodoContratado { Id = 1, CuentaId = 1, SuscripcionId = 1, CodigoPlan = "BASICO", NombrePlan = "Básico", Moneda = "PEN", Importe = 39, Inicio = ahora.AddDays(-40), Fin = ahora.AddDays(-10) });
        db.Set<PagoVerificado>().Add(new PagoVerificado { IntentoPagoId = 99, ReferenciaProveedor = "REF-1", Importe = 39, Moneda = "PEN", VerificadoEl = ahora.AddDays(-40), CentimosDevueltos = 900 });
        await db.SaveChangesAsync();

        var tendencias = await new PanelPlataformaRepository(db).TendenciasAsync(3, ahora);

        var mesActual = ahora.AddHours(-5);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tendencias, Has.Count.EqualTo(3));
            Assert.That((tendencias[^1].Anio, tendencias[^1].Mes), Is.EqualTo((mesActual.Year, mesActual.Month)));
            Assert.That(tendencias.Sum(x => x.PrimerasContrataciones), Is.EqualTo(1));
            Assert.That(tendencias.Sum(x => x.VencidasSinRenovar), Is.EqualTo(1));
            Assert.That(tendencias.Sum(x => x.PeriodosAplicados), Is.EqualTo(1));
            Assert.That(tendencias.Sum(x => x.ImportePeriodos), Is.EqualTo(39));
            Assert.That(tendencias.Sum(x => x.CobradoPasarela), Is.EqualTo(30));
        }
    }
}