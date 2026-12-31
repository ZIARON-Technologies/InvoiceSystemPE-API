using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging.Abstractions;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>
/// Alertas por correo del certificado digital por vencer: solo en los días de aviso y una sola vez por día.
/// </summary>
[TestFixture]
public class EmailAlertsServiceTests
{
    private FixedClock _clock = null;
    private FakePanel _panel = null;
    private InMemoryAudit _audit = null;
    private FakeEmail _email = null;
    private EmailAlertsService _alerts = null;

    /// <summary>15/01/2027, 9:00 en Perú.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FixedClock(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _panel = new FakePanel();
        _audit = new InMemoryAudit();
        _email = new FakeEmail();
        _alerts = new EmailAlertsService(_panel, _audit, _email, _clock, NullLogger<EmailAlertsService>.Instance);
    }

    /// <summary>Avisa a los 30, 7 y 1 día y el mismo día; los demás días no.</summary>
    [TestCase(30, true)]
    [TestCase(7, true)]
    [TestCase(1, true)]
    [TestCase(0, true)]
    [TestCase(10, false)]
    [TestCase(2, false)]
    public async Task Notifies_only_in_the_days_of_notice(int days, bool notifies)
    {
        _panel.Certificates.Add(Certificate(1, days));

        var sentItems = await _alerts.SendPendingAsync();

        Assert.That(sentItems, Is.EqualTo(notifies ? 2 : 0), "Un correo por administrador.");
    }

    /// <summary>Si el proceso corre otra vez el mismo día, no repite el aviso.</summary>
    [Test]
    public async Task Not_repeats_the_notice_the_same_day()
    {
        _panel.Certificates.Add(Certificate(1, 7));

        var first = await _alerts.SendPendingAsync();
        _clock.Now = _clock.Now.AddHours(3);
        var second = await _alerts.SendPendingAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(2));
            Assert.That(second, Is.Zero);
            Assert.That(_email.Sent.OfType<AlertEmail>().First().Message, Does.Contain("vence en 7 días"));
        }
    }

    /// <summary>Sin servicio de correo no se intenta nada.</summary>
    [Test]
    public async Task Without_email_not_sends()
    {
        _email.Available = false;
        _panel.Certificates.Add(Certificate(1, 7));

        Assert.That(await _alerts.SendPendingAsync(), Is.Zero);
    }

    /// <summary>Certificado de una empresa que vence dentro de <paramref name="days"/> días (a las 23:00 de Perú).</summary>
    private static ExpiringCertificate Certificate(int companyId, int days)
    {
        // 23:00 en hora de Perú (sin zona), pasado a UTC restando la diferencia horaria.
        var expires = new DateTime(2027, 1, 15, 23, 0, 0, DateTimeKind.Unspecified).AddDays(days) - InvoiceSystemPE.Domain.Sunat.PeruTime.DifferenceUtc;
        return new ExpiringCertificate(companyId, 1, "Comercial Andina SAC", DateTime.SpecifyKind(expires, DateTimeKind.Utc), [("admin@andina.pe", "Ana"), ("socio@andina.pe", "Luis")]);
    }

    /// <summary>Panel en memoria: solo los certificados por vencer.</summary>
    private sealed class FakePanel : IPanelRepository
    {
        /// <summary>Certificados que devuelve la consulta.</summary>
        public List<ExpiringCertificate> Certificates { get; } = [];

        /// <summary>
        /// Obtiene los comprobantes de una empresa dentro de un período cerrado por fechas.
        /// </summary>
        /// <param name="companyId">Identificador interno de la empresa activa.</param>
        /// <param name="from">Inicio inclusivo en hora de Perú.</param>
        /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
        /// <param name="cancellationToken">Token para cancelar la consulta.</param>
        /// <returns>Filas mínimas para los cálculos y la exportación.</returns>
        public Task<IReadOnlyList<DocumentReportRow>> ListDocumentsAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <summary>
        /// Obtiene el resumen de todas las empresas activas a las que el usuario tiene acceso. La relación se hace
        /// dentro de la consulta para que nunca se pueda pedir la vista de otro usuario.
        /// </summary>
        /// <param name="userPublicId">Identificador público del usuario autenticado.</param>
        /// <param name="from">Inicio inclusivo del período.</param>
        /// <param name="untilExclusive">Fin exclusivo del período.</param>
        /// <param name="cancellationToken">Token para cancelar la consulta.</param>
        /// <returns>Empresas con sus totales y alertas básicas.</returns>
        public Task<IReadOnlyList<MulticompanySummaryRow>> ListMulticompanySummaryAsync(Guid userPublicId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <summary>Empresas activas cuyo certificado vence antes de <paramref name="until"/> (y no venció hace más de un día).</summary>
        /// <param name="from">Límite inferior (UTC).</param>
        /// <param name="until">Límite superior (UTC).</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Las empresas con sus administradores.</returns>
        public Task<IReadOnlyList<ExpiringCertificate>> ExpiringCertificatesAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExpiringCertificate>>([.. Certificates.Where(c => c.CertificateExpiresAt >= from && c.CertificateExpiresAt < until)]);

        /// <summary>
        /// Comprobantes de venta (factura, boleta y notas) de la empresa en un período, con los importes que pide el
        /// Registro de Ventas e Ingresos Electrónico (SIRE).
        /// </summary>
        /// <param name="companyId">Identificador interno de la empresa activa.</param>
        /// <param name="from">Inicio inclusivo en hora de Perú.</param>
        /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
        /// <param name="cancellationToken">Token para cancelar la consulta.</param>
        /// <returns>Filas ordenadas por fecha, tipo, serie y número.</returns>
        public Task<IReadOnlyList<SaleRecordRow>> ListSaleRecordAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}