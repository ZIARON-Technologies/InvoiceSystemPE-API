using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.UnitTests.Autenticacion;

using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>
/// Alertas por correo del certificado digital por vencer: solo en los días de aviso y una sola vez por día.
/// </summary>
[TestFixture]
public class AlertasCorreoServiceTests
{
    private RelojFijo _reloj = null;
    private PanelFalso _panel = null;
    private AuditoriaEnMemoria _auditoria = null;
    private CorreoFalso _correo = null;
    private AlertasCorreoService _alertas = null;

    /// <summary>15/01/2027, 9:00 en Perú.</summary>
    [SetUp]
    public void SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _panel = new PanelFalso();
        _auditoria = new AuditoriaEnMemoria();
        _correo = new CorreoFalso();
        _alertas = new AlertasCorreoService(_panel, _auditoria, _correo, _reloj, NullLogger<AlertasCorreoService>.Instance);
    }

    /// <summary>Avisa a los 30, 7 y 1 día y el mismo día; los demás días no.</summary>
    [TestCase(30, true)]
    [TestCase(7, true)]
    [TestCase(1, true)]
    [TestCase(0, true)]
    [TestCase(10, false)]
    [TestCase(2, false)]
    public async Task Avisa_solo_en_los_dias_de_aviso(int dias, bool avisa)
    {
        _panel.Certificados.Add(Certificado(1, dias));

        var enviados = await _alertas.EnviarPendientesAsync();

        Assert.That(enviados, Is.EqualTo(avisa ? 2 : 0), "Un correo por administrador.");
    }

    /// <summary>Si el proceso corre otra vez el mismo día, no repite el aviso.</summary>
    [Test]
    public async Task No_repite_el_aviso_el_mismo_dia()
    {
        _panel.Certificados.Add(Certificado(1, 7));

        var primera = await _alertas.EnviarPendientesAsync();
        _reloj.Ahora = _reloj.Ahora.AddHours(3);
        var segunda = await _alertas.EnviarPendientesAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera, Is.EqualTo(2));
            Assert.That(segunda, Is.Zero);
            Assert.That(_correo.Enviados.OfType<CorreoAlerta>().First().Mensaje, Does.Contain("vence en 7 días"));
        }
    }

    /// <summary>Sin servicio de correo no se intenta nada.</summary>
    [Test]
    public async Task Sin_correo_no_envia()
    {
        _correo.Disponible = false;
        _panel.Certificados.Add(Certificado(1, 7));

        Assert.That(await _alertas.EnviarPendientesAsync(), Is.Zero);
    }

    /// <summary>Certificado de una empresa que vence dentro de <paramref name="dias"/> días (a las 23:00 de Perú).</summary>
    private static CertificadoPorVencer Certificado(int empresaId, int dias)
    {
        // 23:00 en hora de Perú (sin zona), pasado a UTC restando la diferencia horaria.
        var vence = new DateTime(2027, 1, 15, 23, 0, 0, DateTimeKind.Unspecified).AddDays(dias) - InvoiceSystemPE.Domain.Sunat.HoraPeru.DiferenciaUtc;
        return new CertificadoPorVencer(empresaId, 1, "Comercial Andina SAC", DateTime.SpecifyKind(vence, DateTimeKind.Utc), [("admin@andina.pe", "Ana"), ("socio@andina.pe", "Luis")]);
    }

    /// <summary>Panel en memoria: solo los certificados por vencer.</summary>
    private sealed class PanelFalso : IRepositorioPanel
    {
        /// <summary>Certificados que devuelve la consulta.</summary>
        public List<CertificadoPorVencer> Certificados { get; } = [];

        /// <inheritdoc />
        public Task<IReadOnlyList<FilaReporteComprobante>> ListarComprobantesAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public Task<IReadOnlyList<FilaResumenMultiempresa>> ListarResumenMultiempresaAsync(Guid usuarioIdPublico, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public Task<IReadOnlyList<CertificadoPorVencer>> CertificadosPorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CertificadoPorVencer>>([.. Certificados.Where(c => c.CertificadoVence >= desde && c.CertificadoVence < hasta)]);

        /// <inheritdoc />
        public Task<IReadOnlyList<FilaRegistroVentas>> ListarRegistroVentasAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}