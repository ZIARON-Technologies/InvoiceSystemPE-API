using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>Comprueba la trazabilidad de las alertas del panel.</summary>
[TestFixture]
public sealed class PanelMensajesTests
{
    /// <summary>Los textos variables mantienen códigos estables en la respuesta del servicio.</summary>
    [Test]
    public async Task Alertas_de_comprobantes_incluyen_codigos()
    {
        var servicio = new PanelService(new PanelFalso(), null, null, null, TimeProvider.System);

        var resultado = await servicio.ObtenerEmpresaAsync(1);
        var rechazado = resultado.Value.Alertas.Single(alerta => alerta.Tipo == "error");
        var pendiente = resultado.Value.Alertas.Single(alerta => alerta.Tipo == "advertencia");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rechazado.TitleCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.RejectedTitle));
            Assert.That(rechazado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.Rejected));
            Assert.That(pendiente.TitleCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.PendingTitle));
            Assert.That(pendiente.MessageCode, Is.EqualTo(AppResponseCodes.Messages.DashboardAlerts.Pending));
        }
    }

    private sealed class PanelFalso : IRepositorioPanel
    {
        public Task<IReadOnlyList<FilaReporteComprobante>> ListarComprobantesAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<FilaReporteComprobante> comprobantes =
            [
                new(Guid.NewGuid(), "01", "F001", 1, DateTime.UtcNow, "Cliente", "20131312955", "PEN", 10m, EstadoComprobante.Rechazado, null),
                new(Guid.NewGuid(), "03", "B001", 1, DateTime.UtcNow, "Cliente", "12345678", "PEN", 10m, EstadoComprobante.PendienteEnvio, null)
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