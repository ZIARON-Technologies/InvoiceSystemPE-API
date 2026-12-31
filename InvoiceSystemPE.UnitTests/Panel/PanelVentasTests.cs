using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>Ventas del panel y del reporte: la nota de crédito resta, los dólares van aparte y los filtros se aplican.</summary>
[TestFixture]
public sealed class PanelVentasTests
{
    /// <summary>27/12/2026 10:00 en Lima (15:00 UTC).</summary>
    private static readonly DateTimeOffset Ahora = new(2026, 12, 27, 15, 0, 0, TimeSpan.Zero);

    /// <summary>Hoy, ayer, mes y por tipo con nota de crédito, anulado, rechazado y dólares.</summary>
    [Test]
    public async Task Panel_resta_las_notas_de_credito_y_separa_los_dolares()
    {
        var servicio = new PanelService(new PanelFalso(), null, null, null, new Reloj());

        var panel = (await servicio.ObtenerEmpresaAsync(1)).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(panel.VentasHoy, Is.EqualTo(50m));
            Assert.That(panel.VentasAyer, Is.EqualTo(100m + 800m - 100m), "La nota de crédito de ayer resta.");
            Assert.That(panel.VentasMes, Is.EqualTo(850m));
            Assert.That(panel.VentasMesDolares, Is.EqualTo(20m));
            Assert.That(panel.Anulados, Is.EqualTo(1));
            Assert.That(panel.Rechazados, Is.EqualTo(1));
            Assert.That(panel.PorTipo.Single(t => t.TipoDocumento == "07").Cantidad, Is.EqualTo(1));
            Assert.That(panel.UltimosComprobantes[0].TipoNombre, Is.EqualTo("Boleta electrónica"));
            Assert.That(panel.Alertas.Single(a => a.Tipo == "error").Ruta, Is.EqualTo("/ventas/comprobantes/facturas?estado=Rechazado"));
        }
    }

    /// <summary>El reporte filtra por tipo y estado y da el importe neto de cada fila.</summary>
    [Test]
    public async Task Reporte_filtra_por_tipo_y_estado_con_importe_neto()
    {
        var servicio = new PanelService(new PanelFalso(), null, null, null, new Reloj());

        var notas = (await servicio.ObtenerReporteVentasAsync(1, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 27), new FiltroReporteVentas("07"))).Value;
        var aceptados = (await servicio.ObtenerReporteVentasAsync(1, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 27), new FiltroReporteVentas(Estado: EstadoComprobante.Aceptado))).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notas.Comprobantes.Single().ImporteNeto, Is.EqualTo(-100m));
            Assert.That(notas.Comprobantes.Single().TipoNombre, Is.EqualTo("Nota de crédito electrónica"));
            Assert.That(notas.TotalAceptado, Is.EqualTo(-100m));
            Assert.That(aceptados.Comprobantes, Has.Count.EqualTo(5));
            Assert.That(aceptados.Comprobantes.Select(f => f.EstadoNombre).Distinct(), Is.EquivalentTo(["Aceptado", "Aceptado con observaciones"]), "\"Aceptado\" incluye con observaciones.");
        }
    }

    /// <summary>Reloj fijo.</summary>
    private sealed class Reloj : TimeProvider
    {
        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => Ahora;
    }

    /// <summary>Comprobantes de prueba (fechas en hora de Perú).</summary>
    private sealed class PanelFalso : IRepositorioPanel
    {
        public Task<IReadOnlyList<FilaReporteComprobante>> ListarComprobantesAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
        {
            // Hora de Perú, como guarda la API la fecha de emisión (sin zona).
            var hoy = new DateTime(2026, 12, 27, 9, 0, 0, DateTimeKind.Unspecified);
            var ayer = hoy.AddDays(-1);
            IReadOnlyList<FilaReporteComprobante> comprobantes =
            [
                new(Guid.NewGuid(), "03", "B001", 3, hoy, "Cliente", "-", "PEN", 50m, EstadoComprobante.Aceptado, null),
                new(Guid.NewGuid(), "07", "FC01", 1, ayer.AddHours(2), "Cliente", "20100000009", "PEN", 100m, EstadoComprobante.Aceptado, null) { DocumentoModificado = "F001-00000001" },
                new(Guid.NewGuid(), "01", "F001", 1, ayer, "Cliente", "20100000009", "PEN", 100m, EstadoComprobante.Aceptado, null),
                new(Guid.NewGuid(), "03", "B001", 2, ayer, "Cliente", "12345678", "PEN", 800m, EstadoComprobante.Aceptado, null),
                new(Guid.NewGuid(), "01", "F001", 2, ayer, "Cliente", "20100000009", "USD", 20m, EstadoComprobante.AceptadoConObservaciones, null),
                new(Guid.NewGuid(), "01", "F001", 3, ayer, "Cliente", "20100000009", "PEN", 300m, EstadoComprobante.Anulado, null),
                new(Guid.NewGuid(), "01", "F001", 4, ayer, "Cliente", "20100000009", "PEN", 70m, EstadoComprobante.Rechazado, null)
            ];
            return Task.FromResult(comprobantes);
        }

        public Task<IReadOnlyList<FilaResumenMultiempresa>> ListarResumenMultiempresaAsync(Guid usuarioIdPublico, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<CertificadoPorVencer>> CertificadosPorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<FilaRegistroVentas>> ListarRegistroVentasAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}