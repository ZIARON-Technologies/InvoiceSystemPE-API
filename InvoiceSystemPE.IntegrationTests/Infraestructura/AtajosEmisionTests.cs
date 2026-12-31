using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Atajos de emisión: última venta a un cliente e ítems frecuentes de la empresa activa.</summary>
[TestFixture]
public sealed class AtajosEmisionTests
{
    /// <summary>La última venta ignora rechazos, anulaciones, anticipos y otras empresas.</summary>
    [Test]
    public async Task Ultima_venta_toma_la_mas_reciente_emitida_al_cliente()
    {
        await using var db = CrearContexto();
#pragma warning disable S6562
        Agregar(db, 1, 1, "20100070970", new DateTime(2026, 12, 1), EstadoComprobante.Aceptado, ("Pollo a la brasa", 1, 64));
        Agregar(db, 2, 1, "20100070970", new DateTime(2026, 12, 10), EstadoComprobante.Aceptado, ("1/4 de pollo", 2, 18), ("Gaseosa 1 L", 1, 7));
        Agregar(db, 3, 1, "20100070970", new DateTime(2026, 12, 12), EstadoComprobante.Rechazado, ("Rechazado", 1, 1));
        Agregar(db, 4, 2, "20100070970", new DateTime(2026, 12, 15), EstadoComprobante.Aceptado, ("Otra empresa", 1, 1));
#pragma warning restore S6562
        await db.SaveChangesAsync();
        var servicio = new AtajosEmisionService(new ComprobantesRepository(db), TimeProvider.System);

        var venta = await servicio.UltimaVentaAsync(" 20100070970 ");
        var sinVentas = await servicio.UltimaVentaAsync("10456789012");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(venta.Value.SerieNumero, Is.EqualTo("F001-00000002"));
            Assert.That(venta.Value.Items.Select(i => i.Descripcion), Is.EqualTo(["1/4 de pollo", "Gaseosa 1 L"]));
            Assert.That(venta.Value.Items[0].Cantidad, Is.EqualTo(2));
            Assert.That(sinVentas.Status, Is.True);
            Assert.That(sinVentas.Value, Is.Null);
        }
    }

    /// <summary>Los frecuentes se ordenan por veces vendidas y traen el precio de la última venta.</summary>
    [Test]
    public async Task Frecuentes_ordena_por_veces_y_usa_el_ultimo_precio()
    {
        await using var db = CrearContexto();
        var hoy = DateTime.UtcNow.AddHours(-5).Date;
        Agregar(db, 1, 1, "20100070970", hoy.AddDays(-3), EstadoComprobante.Aceptado, ("Gaseosa 1 L", 1, 6), ("Pollo a la brasa", 1, 60));
        Agregar(db, 2, 1, "10456789012", hoy.AddDays(-1), EstadoComprobante.Aceptado, ("Gaseosa 1 L", 2, 7));
        Agregar(db, 3, 1, "10456789012", hoy.AddDays(-200), EstadoComprobante.Aceptado, ("Antiguo", 1, 1), ("Antiguo", 1, 1), ("Antiguo", 1, 1));
        Agregar(db, 4, 1, "10456789012", hoy.AddDays(-1), EstadoComprobante.Anulado, ("Anulado", 1, 1), ("Anulado", 1, 1), ("Anulado", 1, 1));
        await db.SaveChangesAsync();
        var servicio = new AtajosEmisionService(new ComprobantesRepository(db), TimeProvider.System);

        var frecuentes = (await servicio.FrecuentesAsync("pen")).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(frecuentes.Select(i => i.Descripcion), Is.EqualTo(["Gaseosa 1 L", "Pollo a la brasa"]));
            Assert.That(frecuentes[0].Veces, Is.EqualTo(2));
            Assert.That(frecuentes[0].PrecioUnitario, Is.EqualTo(7));
        }
    }

    private static AppDbContext CrearContexto()
    {
        var empresa = new EmpresaActual();
        empresa.Establecer(1);
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opciones, empresa);
    }

    private static void Agregar(AppDbContext db, int numero, int empresaId, string cliente, DateTime fecha, EstadoComprobante estado, params (string Descripcion, decimal Cantidad, decimal Precio)[] items)
    {
        db.Comprobantes.Add(new Comprobante
        {
            Id = numero,
            EmpresaId = empresaId,
            TipoDocumento = "01",
            Serie = "F001",
            Numero = numero,
            FechaEmision = fecha,
            ClienteTipoDocumento = "6",
            ClienteNumeroDocumento = cliente,
            ClienteNombre = "Cliente",
            MontoEnLetras = "SON CERO",
            Estado = estado,
            Items = [.. items.Select((i, indice) => new ComprobanteItem { EmpresaId = empresaId, Orden = indice + 1, Descripcion = i.Descripcion, Cantidad = i.Cantidad, PrecioUnitario = i.Precio })]
        });
    }
}