using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Cotizaciones y órdenes de contratación.</summary>
public sealed partial class CotizacionPlanesTests
{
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
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.ImporteReferencial, Is.EqualTo(precio));
            Assert.That(resultado.Value.EsReferencial, Is.True);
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

        Assert.That(resultado.Status, Is.False);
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

        Assert.That(resultado.Status, Is.False);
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
            Assert.That(primera.Status, Is.True);
            Assert.That(repetida.Value.IdPublico, Is.EqualTo(primera.Value.IdPublico));
            Assert.That(distinta.Status, Is.False);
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
            Assert.That(resultado.Status, Is.False);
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
            Assert.That(primera.Status, Is.True);
            Assert.That(ajena.Status, Is.False);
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
            Assert.That(orden.Status, Is.True);
            Assert.That((await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Value.IdPublico)).Status, Is.False);
            Assert.That((await servicio.AceptarCambioAsync(1, propietario, orden.Value.IdPublico, new SolicitudAceptacionCambio(true, orden.Value))).Status, Is.True);
        }

        var primera = await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Value.IdPublico);
        var repetida = await servicio.AplicarCambioSinCobroAsync(1, propietario, orden.Value.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(repetida.Status, Is.True);
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<PeriodoContratado>().CountAsync(x => x.OrdenCambioSinCobroId != null), Is.EqualTo(1));
            Assert.That(await db.Auditorias.CountAsync(x => x.Accion == "suscripcion.cambio.sin-cobro"), Is.EqualTo(1));
        }
        var historial = await servicio.ListarAsync(1, propietario, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(historial.Value.Items.Single().Inicio, Is.EqualTo(orden.Value.InicioPropuesto));
            Assert.That(historial.Value.Items.Single().PagoVerificado, Is.False);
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
            Assert.That(primera.Status, Is.True);
            Assert.That(repetida.Value.IdPublico, Is.EqualTo(primera.Value.IdPublico));
            Assert.That(primera.Value.InicioPropuesto, Is.EqualTo(fin));
            Assert.That(primera.Value.CotizacionVenceEl, Is.GreaterThan(DateTime.UtcNow));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Value.CotizacionVenceEl, Is.LessThanOrEqualTo(fin));
            Assert.That(distinta.Status, Is.False);
            Assert.That(ajena.Status, Is.False);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).PeriodoOrigenId, Is.EqualTo(actual.PeriodoContratado.Id));
            Assert.That(await db.Set<PagoVerificado>().CountAsync(), Is.Zero);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }

        var sinAceptar = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Value.IdPublico, Confirmar(primera.Value));
        Assert.That(sinAceptar.Status, Is.False);
        var alterada = await servicio.AceptarCambioAsync(1, propietario, primera.Value.IdPublico, new SolicitudAceptacionCambio(true, primera.Value with { Importe = 1 }));
        var ajenaAceptacion = await servicio.AceptarCambioAsync(1, Guid.NewGuid(), primera.Value.IdPublico, new SolicitudAceptacionCambio(true, primera.Value));
        var aceptada = await servicio.AceptarCambioAsync(1, propietario, primera.Value.IdPublico, new SolicitudAceptacionCambio(true, primera.Value));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(alterada.Status, Is.False);
            Assert.That(ajenaAceptacion.Status, Is.False);
            Assert.That(aceptada.Status, Is.True);
            Assert.That((await db.Set<OrdenContratacion>().SingleAsync()).CambioAceptadoPor, Is.EqualTo(propietario));
        }

        var checkout = await CrearCheckout(db, new PasarelaFalsa()).PrepararAsync(1, propietario, primera.Value.IdPublico, Confirmar(primera.Value));
        var cargo = await CrearCargos(db, new PasarelaCargosFalsa()).CrearAsync(1, propietario, primera.Value.IdPublico, new SolicitudCargoTokenizado { Token = "tkn_test_ficticio", AceptaCondiciones = true, Condiciones = Confirmar(primera.Value).Condiciones });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(checkout.Status, Is.True);
            Assert.That(cargo.Status, Is.False);
            Assert.That(await db.Set<IntentoPago>().CountAsync(), Is.EqualTo(1));
        }

        var finCercano = DateTime.UtcNow.AddMinutes(2);
        actual.FechaFin = finCercano;
        actual.PeriodoContratado.Fin = finCercano;
        await db.SaveChangesAsync();
        var cercana = await servicio.CrearCambioAsync(1, propietario, solicitud with { ClaveIdempotencia = Guid.NewGuid() });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cercana.Status, Is.True);
            Assert.That(cercana.Value.CotizacionVenceEl, Is.EqualTo(finCercano));
        }
        var plan = await db.Planes.SingleAsync(x => x.Codigo == "BASICO");
        plan.PrecioAnual++;
        await db.SaveChangesAsync();
        var precioCambiado = await servicio.AceptarCambioAsync(1, propietario, cercana.Value.IdPublico, new SolicitudAceptacionCambio(true, cercana.Value));
        Assert.That(precioCambiado.Status, Is.False);
        plan.PrecioAnual--;
        var vencimiento = DateTime.UtcNow.AddMinutes(-1);
        (await db.Set<OrdenContratacion>().SingleAsync(x => x.IdPublico == cercana.Value.IdPublico)).CotizacionVenceEl = vencimiento;
        await db.SaveChangesAsync();
        var vencida = await servicio.AceptarCambioAsync(1, propietario, cercana.Value.IdPublico, new SolicitudAceptacionCambio(true, cercana.Value with { CotizacionVenceEl = vencimiento }));
        Assert.That(vencida.Status, Is.False);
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
            Assert.That(renovacion.Status, Is.True);
            Assert.That(renovacion.Value.ImporteReferencial, Is.EqualTo(39));
            Assert.That(mejora.Status, Is.True);
            Assert.That(mejora.Value.CreditoNoConsumido, Is.Zero);
            Assert.That(mejora.Value.ImporteReferencial, Is.EqualTo(19.50m));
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
            Assert.That(cotizacion.Status, Is.True);
            Assert.That(cotizacion.Value.CreditoNoConsumido, Is.EqualTo(15m));
            Assert.That(cotizacion.Value.CostoProporcional, Is.EqualTo(45m));
            Assert.That(cotizacion.Value.ImporteReferencial, Is.EqualTo(30m));
        }

        actual.PeriodoContratado.ValorParaCredito = 100m;
        await db.SaveChangesAsync();
        var excedente = await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(excedente.Status, Is.False);
            Assert.That(excedente.Message, Does.Contain("crédito"));
        }

        destino.PrecioMensual = 50;
        await db.SaveChangesAsync();
        Assert.That((await servicio.ConsultarAsync(1, propietario, new SolicitudCotizacionCambio("BASICO", CicloFacturacion.Mensual, false))).Status, Is.False);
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
            Assert.That(inmediata.Status, Is.True);
            Assert.That(inmediata.Value.CreditoNoConsumido, Is.EqualTo(17.50m));
            Assert.That(inmediata.Value.CostoProporcional, Is.EqualTo(30m));
            Assert.That(inmediata.Value.ImporteReferencial, Is.EqualTo(12.50m));
            Assert.That(inmediata.Value.FinPropuesto, Is.EqualTo(fin));
            Assert.That(alFinal.Value.InicioPropuesto, Is.EqualTo(fin));
            Assert.That(alFinal.Value.ImporteReferencial, Is.EqualTo(390m));
            Assert.That(cambioCiclo.Status, Is.False);
            Assert.That(ajena.Status, Is.False);
            Assert.That(reduceIlimitado.Status, Is.False);
            Assert.That(pierdeApi.Status, Is.False);
            Assert.That(reduccionProgramada.Status, Is.True);
            Assert.That(await db.Set<OrdenContratacion>().CountAsync(), Is.Zero);
            Assert.That(await db.Suscripciones.CountAsync(), Is.EqualTo(1));
        }
    }
}