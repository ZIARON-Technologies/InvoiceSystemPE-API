using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging.Abstractions;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Subscriptions;

/// <summary>Avisos de renovación del plan: solo en los días de aviso, a los propietarios y una sola vez por día.</summary>
[TestFixture]
public class RenewalNoticeServiceTests
{
    private FixedClock _clock = null;
    private FakeNotices _notices = null;
    private FakeEmail _email = null;
    private RenewalNoticeService _service = null;

    /// <summary>15/01/2027, 9:00 en Perú.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FixedClock(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _notices = new FakeNotices();
        _email = new FakeEmail();
        _service = new RenewalNoticeService(_notices, _email, _clock, NullLogger<RenewalNoticeService>.Instance);
    }

    /// <summary>Avisa a los 7, 3 y 1 día y el mismo día; los demás días no.</summary>
    [TestCase(7, true)]
    [TestCase(3, true)]
    [TestCase(1, true)]
    [TestCase(0, true)]
    [TestCase(5, false)]
    [TestCase(2, false)]
    public async Task Notifies_only_in_the_days_of_notice(int days, bool notifies)
    {
        _notices.Subscriptions.Add(Subscription(1, days));

        var sentItems = await _service.SendPendingAsync();

        Assert.That(sentItems, Is.EqualTo(notifies ? 2 : 0), "Un correo por propietario.");
    }

    /// <summary>Si el proceso corre otra vez el mismo día, no repite el aviso.</summary>
    [Test]
    public async Task Not_repeats_the_notice_the_same_day()
    {
        _notices.Subscriptions.Add(Subscription(1, 3));

        var first = await _service.SendPendingAsync();
        _clock.Now = _clock.Now.AddHours(3);
        var second = await _service.SendPendingAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(2));
            Assert.That(second, Is.Zero);
            Assert.That(_email.Sent.OfType<AlertEmail>().First().Message, Does.Contain("Pyme vence en 3 días"));
            Assert.That(_email.Sent.OfType<AlertEmail>().First().Path, Is.EqualTo("/settings/plan"));
        }
    }

    /// <summary>El mismo día del vencimiento el texto lo dice.</summary>
    [Test]
    public async Task The_day_of_expiration_notifies_that_expires_today()
    {
        _notices.Subscriptions.Add(Subscription(1, 0));

        await _service.SendPendingAsync();

        Assert.That(_email.Sent.OfType<AlertEmail>().First().Message, Does.Contain("vence hoy"));
    }

    /// <summary>Sin servicio de correo no se intenta nada ni se registra el aviso.</summary>
    [Test]
    public async Task Without_email_not_sends()
    {
        _email.Available = false;
        _notices.Subscriptions.Add(Subscription(1, 3));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _service.SendPendingAsync(), Is.Zero);
            Assert.That(_notices.Registered, Is.Empty);
        }
    }

    /// <summary>Suscripción de una cuenta que vence dentro de <paramref name="days"/> días (a las 23:00 de Perú).</summary>
    private static ExpiringSubscription Subscription(int accountId, int days)
    {
        var expires = new DateTime(2027, 1, 15, 23, 0, 0, DateTimeKind.Unspecified).AddDays(days) - InvoiceSystemPE.Domain.Sunat.PeruTime.DifferenceUtc;
        return new ExpiringSubscription(accountId, "Pyme", DateTime.SpecifyKind(expires, DateTimeKind.Utc), [("duena@andina.pe", "Ana"), ("socio@andina.pe", "Luis")]);
    }

    /// <summary>Repositorio en memoria de suscripciones y avisos.</summary>
    private sealed class FakeNotices : IRenewalNoticeRepository
    {
        /// <summary>Suscripciones que devuelve la consulta.</summary>
        public List<ExpiringSubscription> Subscriptions { get; } = [];

        /// <summary>Avisos registrados.</summary>
        public List<(int AccountId, string Action, DateTime Date)> Registered { get; } = [];

        /// <summary>
        /// Suscripciones activas y pagadas de cuentas activas cuyo período termina en el rango indicado, sin un período
        /// siguiente ya contratado ni bloqueo por pago.
        /// </summary>
        /// <param name="from">Inicio UTC del rango (inclusive).</param>
        /// <param name="until">Fin UTC del rango (exclusivo).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>Suscripciones por vencer con los propietarios a quienes avisar.</returns>
        public Task<IReadOnlyList<ExpiringSubscription>> ExpiringAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExpiringSubscription>>([.. Subscriptions.Where(s => s.Expires >= from && s.Expires < until)]);

        /// <summary>Indica si el aviso ya se registró para la cuenta desde la fecha indicada.</summary>
        /// <param name="accountId">Cuenta avisada.</param>
        /// <param name="action">Acción de auditoría del aviso.</param>
        /// <param name="from">Inicio UTC del día del aviso.</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns><see langword="true"/> si el aviso ya salió.</returns>
        public Task<bool> RegisteredNoticeAsync(int accountId, string action, DateTime from, CancellationToken cancellationToken = default) =>
            Task.FromResult(Registered.Exists(r => r.AccountId == accountId && r.Action == action && r.Date >= from));

        /// <summary>Deja constancia del aviso en la auditoría de la cuenta.</summary>
        /// <param name="accountId">Cuenta avisada.</param>
        /// <param name="action">Acción de auditoría del aviso.</param>
        /// <param name="dateUtc">Fecha UTC del registro.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Tarea de la operación.</returns>
        public Task RegisterNoticeAsync(int accountId, string action, DateTime dateUtc, CancellationToken cancellationToken = default)
        {
            Registered.Add((accountId, action, dateUtc));
            return Task.CompletedTask;
        }
    }
}