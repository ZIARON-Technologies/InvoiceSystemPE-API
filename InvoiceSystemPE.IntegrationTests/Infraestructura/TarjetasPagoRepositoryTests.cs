using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica la reserva y aislamiento de referencias de tarjetas por cuenta.</summary>
[TestFixture]
public sealed class TarjetasPagoRepositoryTests
{
    /// <summary>La misma clave no crea otra reserva y una cuenta no ve las tarjetas de otra.</summary>
    [Test]
    public async Task Reserva_es_idempotente_y_separa_cuentas()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        contexto.Cuentas.AddRange(new Cuenta { Id = 1 }, new Cuenta { Id = 2 });
        await contexto.SaveChangesAsync();
        var repositorio = new TarjetasPagoRepository(contexto);
        var clave = Guid.NewGuid();
        var (tarjeta, creada) = await repositorio.ReservarAsync(new TarjetaPago { CuentaId = 1, ClaveIdempotencia = clave, Estado = EstadoTarjetaPago.Preparando });
        var (repetidaTarjeta, repetidaCreada) = await repositorio.ReservarAsync(new TarjetaPago { CuentaId = 1, ClaveIdempotencia = clave, Estado = EstadoTarjetaPago.Preparando });
        var (_, otraCreada) = await repositorio.ReservarAsync(new TarjetaPago { CuentaId = 2, ClaveIdempotencia = clave, Estado = EstadoTarjetaPago.Preparando });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(creada, Is.True);
            Assert.That(repetidaCreada, Is.False);
            Assert.That(repetidaTarjeta.Id, Is.EqualTo(tarjeta.Id));
            Assert.That(otraCreada, Is.True);
            Assert.That(await repositorio.ListarAsync(1), Has.Count.EqualTo(1));
            Assert.That(await repositorio.ListarAsync(2), Has.Count.EqualTo(1));
        }
    }

    /// <summary>Un resultado incierto no permite activar ni sustituir la referencia pendiente.</summary>
    [Test]
    public async Task Resultado_desconocido_no_puede_activarse()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        contexto.Cuentas.Add(new Cuenta { Id = 1 });
        await contexto.SaveChangesAsync();
        var repositorio = new TarjetasPagoRepository(contexto);
        var (tarjeta, _) = await repositorio.ReservarAsync(new TarjetaPago { CuentaId = 1, ClaveIdempotencia = Guid.NewGuid(), Estado = EstadoTarjetaPago.Preparando });

        Assert.That(await repositorio.GuardarClienteAsync(tarjeta.Id, "referencia-protegida"), Is.True);
        await repositorio.MarcarDesconocidaAsync(tarjeta.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repositorio.ActivarAsync(tarjeta.Id, "tarjeta-protegida", "Visa", "1234"), Is.False);
            Assert.That((await repositorio.ListarAsync(1))[0].Estado, Is.EqualTo(EstadoTarjetaPago.ResultadoDesconocido));
        }
    }

    /// <summary>El panel muestra solo pendientes y no devuelve referencias cifradas.</summary>
    [Test]
    public async Task Panel_lista_registros_y_eliminaciones_pendientes()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var contexto = new AppDbContext(opciones, new EmpresaActual());
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta" };
        contexto.Cuentas.Add(cuenta);
        contexto.AddRange(
            new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.ResultadoDesconocido, ClienteProtegido = "referencia-secreta" },
            new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Retirada, EliminacionSolicitadaEl = DateTime.UtcNow, TarjetaProtegida = "otra-referencia-secreta" },
            new TarjetaPago { Cuenta = cuenta, Estado = EstadoTarjetaPago.Activa });
        await contexto.SaveChangesAsync();

        var (items, total) = await new PanelPlataformaRepository(contexto).ListarTarjetasPendientesAsync(1, 10);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(total, Is.EqualTo(2));
            Assert.That(items.Select(x => x.Estado), Does.Contain(EstadoTarjetaPago.ResultadoDesconocido));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Select(x => x.Estado), Does.Contain(EstadoTarjetaPago.Retirada));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(items), Does.Not.Contain("referencia-secreta"));
        }
    }
}