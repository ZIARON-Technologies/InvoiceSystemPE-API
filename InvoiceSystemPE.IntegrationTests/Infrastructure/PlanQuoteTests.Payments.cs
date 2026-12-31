using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.TestDoubles;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Checkout, cargos, notificaciones, incidencias y conciliación.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>Preparar dos veces el checkout usa una sola orden externa y no activa el plan.</summary>
    [Test]
    public async Task Checkout_prepares_one_time_without_activate_subscription()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway();
        var service = CreateCheckout(db, gateway);

        var first = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var repeated = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var foreign = await service.GetAsync(1, Guid.NewGuid(), order.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Status, Is.EqualTo(PaymentAttemptStatus.Prepared));
            Assert.That(first.Value.ProviderReference, Is.EqualTo("ord_test_123"));
            Assert.That(repeated.Value.PublicId, Is.EqualTo(first.Value.PublicId));
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(foreign.Status, Is.False);
            Assert.That((await db.Subscriptions.SingleAsync()).Status, Is.EqualTo(SubscriptionStatus.Test));
        }
    }

    /// <summary>Rechaza teléfonos mal formados antes de invocar al proveedor.</summary>
    [TestCase("+++++++")]
    [TestCase("123+4567")]
    [TestCase("++51987654321")]
    public async Task Checkout_rejects_phones_bad_formed_without_call_to_gateway(string phone)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway();
        var result = await CreateCheckout(db, gateway).PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value) with { Phone = phone });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Invalid));
            Assert.That(gateway.Calls, Is.Zero);
        }
    }

    /// <summary>Un fallo de red queda como resultado desconocido y jamás se reenvía automáticamente.</summary>
    [Test]
    public async Task Checkout_with_response_lost_not_retries()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { Failure = true };
        var service = CreateCheckout(db, gateway);

        var first = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var repeated = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(repeated.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(first.Value.PublicKey, Is.Null);
            Assert.That(gateway.Calls, Is.EqualTo(1));
        }
    }

    /// <summary>Una respuesta con importe incorrecto nunca se presenta como checkout listo.</summary>
    [Test]
    public async Task Checkout_with_amount_incorrect_not_confirms()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCheckout(db, new FakeGateway { IncorrectAmount = true });

        var result = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(result.Value.ProviderReference, Is.Null);
            Assert.That(result.Value.PublicKey, Is.Null);
            Assert.That((await db.Subscriptions.SingleAsync()).Status, Is.EqualTo(SubscriptionStatus.Test));
        }
    }

    /// <summary>Una sesión Izipay se reserva una sola vez, incluso si se pierde la respuesta.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Session_izipay_reservation_before_of_query_and_not_repeats(bool failure)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var created = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        Assert.That(created.Status, Is.True);
        var gateway = new FakeIzipaySessionGateway(failure);
        var service = new IzipaySessionService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new CouponRepository(db), CreateService(db), null, gateway, new CheckoutOptions { ValidityMinutes = 60 }, new IzipayCheckoutOptions { SessionMinutes = 15 }, TimeProvider.System);
        var input = new IzipaySessionRequest(true, Confirm(created.Value).Terms);

        var foreign = await service.PrepareAsync(1, Guid.NewGuid(), created.Value.PublicId, input);
        var first = await service.PrepareAsync(1, owner, created.Value.PublicId, input);
        var repeated = await service.PrepareAsync(1, owner, created.Value.PublicId, input);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.Status, Is.False);
            Assert.That(first.Status, Is.EqualTo(!failure));
            Assert.That(repeated.Status, Is.False);
            Assert.That(gateway.Calls, Is.EqualTo(1));
        }
        var attempt = await db.Set<PaymentAttempt>().Include(x => x.IzipaySession).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(attempt.Status, Is.EqualTo(failure ? PaymentAttemptStatus.UnknownResult : PaymentAttemptStatus.Prepared));
            Assert.That(attempt.IzipaySession, Is.Not.Null);
            Assert.That(attempt.ProviderReference, Is.Null);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
        }
        if (!failure)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.Value.Token, Has.Length.EqualTo(255));
                Assert.That(first.Value.Transaction, Is.EqualTo(attempt.IzipaySession.Transaction));
            }
        }
    }

    /// <summary>
    /// Una notificación Izipay firmada y coincidente registra el pago y activa el período una sola vez; una firma
    /// alterada, otro importe o un código distinto de 00 no registran nada.
    /// </summary>
    [Test]
    public async Task Notification_izipay_signed_active_one_time_and_rejects_alterations()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var created = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var session = new IzipaySessionService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new CouponRepository(db), CreateService(db), null, new FakeIzipaySessionGateway(false), new CheckoutOptions { ValidityMinutes = 60 }, new IzipayCheckoutOptions { SessionMinutes = 15 }, TimeProvider.System, new VerifiedPaymentRepository(db));
        var prepared = await session.PrepareAsync(1, owner, created.Value.PublicId, new IzipaySessionRequest(true, Confirm(created.Value).Terms));
        Assert.That(prepared.Status, Is.True);
        var initialStatus = await session.GetAsync(1, owner, created.Value.PublicId);
        var foreignStatus = await session.GetAsync(1, Guid.NewGuid(), created.Value.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((prepared.Value.MerchantCode, prepared.Value.Amount, prepared.Value.Currency), Is.EqualTo(("4001061", 39m, "PEN")));
            Assert.That(initialStatus.Value.Status, Is.EqualTo("prepared"));
            Assert.That(foreignStatus.Status, Is.False);
        }

        const string password = "clave-hash-de-prueba-0123456789";
        var options = Microsoft.Extensions.Options.Options.Create(new InvoiceSystemPE.Infrastructure.Payments.IzipaySessionOptions { Enabled = true, EnabledNotifications = true, MaxNotificationBytes = 65536, MerchantCode = "4001061", HashKey = password });
        var audit = new FakeAudit();
        var processor = new IzipayNotificationProcessor(new InvoiceSystemPE.Infrastructure.Payments.IzipayNotificationChecker(options), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), audit, TimeProvider.System);
        var transaction = prepared.Value.Transaction;
        string Payload(string code, string amount) => System.Text.Json.JsonSerializer.Serialize(new
        {
            code,
            transactionId = transaction,
            response = new { order = new[] { new { orderNumber = prepared.Value.OrderNumber, currency = "PEN", amount } }, card = new { pan = "511842******6017" }, merchant = new { merchantCode = "4001061" } }
        });
        static string Sign(string text) => Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password), System.Text.Encoding.UTF8.GetBytes(text)));
        ReceivedIzipayNotification Notification(string payload, string signature) => new(transaction, transaction, payload, signature);

        var altered = await processor.ProcessAsync(Notification(Payload("00", "39.00"), Sign(Payload("00", "1.00"))));
        var otherAmount = await processor.ProcessAsync(Notification(Payload("00", "1.00"), Sign(Payload("00", "1.00"))));
        var rejected = await processor.ProcessAsync(Notification(Payload("05", "39.00"), Sign(Payload("05", "39.00"))));
        Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        var valid = await processor.ProcessAsync(Notification(Payload("00", "39.00"), Sign(Payload("00", "39.00"))));
        var repeated = await processor.ProcessAsync(Notification(Payload("00", "39.00"), Sign(Payload("00", "39.00"))));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(altered.Status, Is.False);
            Assert.That(otherAmount.Value, Is.False);
            Assert.That(rejected.Value, Is.False);
            Assert.That(valid.Value, Is.True);
            Assert.That(repeated.Value, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That(audit.Records.Count(x => x.Result == AuditResults.Success), Is.EqualTo(1));
            Assert.That(audit.Records.Any(x => x.Detail?.Contains("511842") == true), Is.False);
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.RegisteredVerifiedPayment), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.AppliedPaidPeriod), Is.EqualTo(1));
            Assert.That((await session.GetAsync(1, owner, created.Value.PublicId)).Value.Status, Is.EqualTo("payment-recorded"));
        }
    }

    /// <summary>
    /// Un intento Izipay sin notificación no se puede cerrar antes de la gracia ni sin operador con MFA; al cerrarlo deja de
    /// bloquear nuevos pagos, queda auditado y un cobro tardío del mismo intento va a revisión sin activar nada.
    /// </summary>
    [Test]
    public async Task Closing_of_attempt_expired_releases_the_account_and_a_charge_late_remains_in_review()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        var operatorName = new AppUser { Id = 900, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "hash", Active = true, MfaEnabled = true };
        var withoutMfa = new AppUser { Id = 901, Email = "sinmfa@example.invalid", Names = "Sin", PaternalSurname = "Mfa", MaternalSurname = "Prueba", PasswordHash = "hash", Active = true };
        db.AddRange(operatorName, withoutMfa);
        await db.SaveChangesAsync();
        var created = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var session = new IzipaySessionService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new CouponRepository(db), CreateService(db), null, new FakeIzipaySessionGateway(false), new CheckoutOptions { ValidityMinutes = 60 }, new IzipayCheckoutOptions { SessionMinutes = 15 }, TimeProvider.System, new VerifiedPaymentRepository(db));
        var prepared = await session.PrepareAsync(1, owner, created.Value.PublicId, new IzipaySessionRequest(true, Confirm(created.Value).Terms));
        Assert.That(prepared.Status, Is.True);
        var repository = new PaymentAttemptRepository(db);
        var orderId = created.Value.PublicId;
        var grace = TimeSpan.FromHours(24);
        var now = DateTime.UtcNow;

        var before = await repository.CloseWithoutPaymentAsync(orderId, operatorName.PublicId, "Revisado en el panel", grace, now);
        var operatorWithoutMfa = await repository.CloseWithoutPaymentAsync(orderId, withoutMfa.PublicId, "Revisado en el panel", grace, now.AddDays(3));
        var closed = await repository.CloseWithoutPaymentAsync(orderId, operatorName.PublicId, "Revisado en el panel", grace, now.AddDays(3));
        var repeated = await repository.CloseWithoutPaymentAsync(orderId, operatorName.PublicId, "Revisado en el panel", grace, now.AddDays(3));
        var otherOrder = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var newSession = await session.PrepareAsync(1, owner, otherOrder.Value.PublicId, new IzipaySessionRequest(true, Confirm(otherOrder.Value).Terms));
        var closedAttempt = await db.Set<PaymentAttempt>().AsNoTracking().Include(x => x.Order).SingleAsync(x => x.Order.PublicId == orderId);
        var late = await new VerifiedPaymentRepository(db).RegisterAsync(new VerifiedPayment { PaymentAttemptId = closedAttempt.Id, ProviderReference = "izipay:late", Amount = 39, Currency = "PEN", VerifiedAt = now.AddDays(3) });
        var applied = await new PaymentApplicationRepository(db).ApplyFromTestAsync(closedAttempt.Order.AccountId, late.Id, now.AddDays(3));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before, Is.EqualTo(AttemptClosingResult.NotExpired));
            Assert.That(operatorWithoutMfa, Is.EqualTo(AttemptClosingResult.ValidNotOperator));
            Assert.That(closed, Is.EqualTo(AttemptClosingResult.Closed));
            Assert.That(repeated, Is.EqualTo(AttemptClosingResult.AllowedNotStatus));
            Assert.That(closedAttempt.Status, Is.EqualTo(PaymentAttemptStatus.ClosedWithoutPayment));
            Assert.That(newSession.Status, Is.True, "Un intento cerrado ya no bloquea el pago de otra orden.");
            Assert.That(late.RequiredReview, Is.True);
            Assert.That(applied, Is.Null);
            Assert.That(await db.Audits.CountAsync(x => x.Action == AuditActions.ClosedAttemptWithoutPayment), Is.EqualTo(1));
            Assert.That((await session.GetAsync(1, owner, orderId)).Value.Status, Is.EqualTo("in-review"));
        }
    }

    /// <summary>Sin plazo de gracia configurado, plataforma no puede cerrar intentos.</summary>
    [Test]
    public async Task Closing_of_attempt_without_deadline_configured_remains_disabled()
    {
        await using var db = CreateContext();
        var service = new AdministrativeReconciliationService(new UserRepository(db), new PaymentAttemptRepository(db), new FakeAudit(), new FakeGateway(), new FakeChargeGateway(), null, null, TimeProvider.System);

        var result = await service.CloseWithoutPaymentAsync(Guid.NewGuid(), Guid.NewGuid(), new AttemptClosingRequest("Revisado", true));
        var withoutConfirm = await service.CloseWithoutPaymentAsync(Guid.NewGuid(), Guid.NewGuid(), new AttemptClosingRequest("Revisado", false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Conflict));
            Assert.That(withoutConfirm.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Invalid));
        }
    }

    /// <summary>Un precio alterado antes de reservar impide iniciar un pago de la orden anterior.</summary>
    [Test]
    public async Task Reservation_rejects_price_initial_modified()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var created = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        Assert.That(created.Status, Is.True);
        var order = await db.Set<SubscriptionOrder>().SingleAsync();
        var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
        plan.MonthlyPrice = 45;
        await db.SaveChangesAsync();
        var attempt = new PaymentAttempt { SubscriptionOrderId = order.Id, AcceptedBy = owner, AcceptedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(10), Status = PaymentAttemptStatus.Preparing };
        var repo = new PaymentAttemptRepository(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repo.ReserveAsync(1, attempt), Is.EqualTo(PaymentReservationResult.ExistsPendingOtherOrder));
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
        }
        var voucher = new TransferVoucher { AccountId = 1, SubscriptionOrderId = order.Id, TransferDestinationId = (await db.Set<TransferDestination>().SingleAsync()).Id, Path = "prueba", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = owner };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await new TransferVoucherRepository(db, new FakeVoucherStore()).RegisterAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]), Is.Null);
            Assert.That(await db.Set<TransferVoucher>().CountAsync(), Is.Zero);
        }
        plan.MonthlyPrice = 39;
        await db.SaveChangesAsync();
        Assert.That(await repo.ReserveAsync(1, attempt), Is.EqualTo(PaymentReservationResult.Created));
    }

    /// <summary>Solo se registra una verificación cuando el proveedor confirma el pago con datos coincidentes.</summary>
    [Test]
    public async Task Verification_of_payment_active_the_plan_of_way_idempotent()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var plan = await db.Plans.SingleAsync(p => p.Code == "BASIC");
        plan.MaxCompanies = 2;
        plan.AllowsApi = true;
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        plan.MaxCompanies = 1;
        plan.AllowsApi = false;
        await db.SaveChangesAsync();
        var service = CreateCheckout(db, new FakeGateway());
        await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        var first = await service.VerifyPaymentAsync(1, owner, order.Value.PublicId);
        var second = await service.VerifyPaymentAsync(1, owner, order.Value.PublicId);
        var foreign = await service.VerifyPaymentAsync(1, Guid.NewGuid(), order.Value.PublicId);
        var status = await new SubscriptionService(new SubscriptionRepository(db), new SecurityRepository(db), new FixedRequestLanguage(), TimeProvider.System).GetAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(first.Value.ApplicationPending, Is.False);
            Assert.That(first.Value.Start, Is.Not.Null);
            Assert.That(first.Value.End, Is.EqualTo(first.Value.Start.Value.AddMonths(1)));
            Assert.That(second.Value.PublicId, Is.EqualTo(first.Value.PublicId));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).AcceptedBy, Is.EqualTo(owner));
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).AcceptedAt, Is.Not.Null);
            Assert.That(await db.Subscriptions.CountAsync(s => s.Status == SubscriptionStatus.Active), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That(status.Value.MaxCompanies, Is.EqualTo(2));
            Assert.That(status.Value.AllowsApi, Is.True);
            Assert.That(foreign.Status, Is.False);
        }
    }

    /// <summary>Un pago anterior sin aceptación registrada queda conciliable y no activa el plan.</summary>
    [Test]
    public async Task Payment_without_acceptance_registered_not_active_the_plan()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCheckout(db, new FakeGateway());
        await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var attempt = await db.Set<PaymentAttempt>().SingleAsync();
        attempt.AcceptedBy = null;
        attempt.AcceptedAt = null;
        await db.SaveChangesAsync();

        var checkoutQuery = await service.GetAsync(1, owner, order.Value.PublicId);
        var preparation = await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var result = await service.VerifyPaymentAsync(1, owner, order.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(checkoutQuery.Status, Is.False);
            Assert.That(preparation.Status, Is.False);
            Assert.That(result.Value.ApplicationPending, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una orden que el proveedor mantiene pendiente no registra un pago.</summary>
    [Test]
    public async Task Payment_pending_not_records_verification()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCheckout(db, new FakeGateway { StatusQuery = "pending" });
        await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        var result = await service.VerifyPaymentAsync(1, owner, order.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>El estado pagado no basta si el importe consultado no coincide con la orden comercial.</summary>
    [Test]
    public async Task Payment_with_amount_different_not_records_verification()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCheckout(db, new FakeGateway { AlterAmountOnQuery = true });
        await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        var result = await service.VerifyPaymentAsync(1, owner, order.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un cargo tokenizado de prueba requiere aceptación y programa el cambio una sola vez.</summary>
    [Test]
    public async Task Charge_of_change_requires_acceptance_and_confirms_one_time()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = DateTime.UtcNow.AddDays(-10);
        var end = start.AddDays(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var order = await service.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Annual, true, 390, Guid.NewGuid()));
        var gateway = new FakeChargeGateway();
        var charges = CreateCharges(db, gateway);
        var request = new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await charges.CreateAsync(1, owner, order.Value.PublicId, request)).Status, Is.False);
            Assert.That(gateway.Calls, Is.Zero);
            Assert.That((await service.AcceptChangeAsync(1, owner, order.Value.PublicId, new ChangeAcceptanceRequest(true, order.Value))).Status, Is.True);
        }

        var first = await charges.CreateAsync(1, owner, order.Value.PublicId, request);
        var repeated = await charges.CreateAsync(1, owner, order.Value.PublicId, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Status, Is.True);
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync(x => x.VerifiedPaymentId != null)).Start, Is.EqualTo(end));
        }
    }

    /// <summary>Un checkout de prueba confirmado programa el cambio una sola vez.</summary>
    [Test]
    public async Task Checkout_of_change_accepted_program_after_confirm_payment()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = DateTime.UtcNow.AddDays(-10);
        var end = start.AddDays(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var order = await service.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Annual, true, 390, Guid.NewGuid()));
        Assert.That((await service.AcceptChangeAsync(1, owner, order.Value.PublicId, new ChangeAcceptanceRequest(true, order.Value))).Status, Is.True);
        var gateway = new FakeGateway { StatusQuery = "pending" };
        var checkout = CreateCheckout(db, gateway);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value))).Status, Is.True);
            Assert.That((await checkout.VerifyPaymentAsync(1, owner, order.Value.PublicId)).Status, Is.False);
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(1));
        }
        gateway.StatusQuery = "paid";
        var confirmed = await checkout.VerifyPaymentAsync(1, owner, order.Value.PublicId);
        var repeated = await checkout.VerifyPaymentAsync(1, owner, order.Value.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmed.Status, Is.True);
            Assert.That(confirmed.Value.ApplicationPending, Is.False);
            Assert.That(confirmed.Value.Start, Is.EqualTo(end));
            Assert.That(repeated.Value.PublicId, Is.EqualTo(confirmed.Value.PublicId));
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(2));
            Assert.That(gateway.Calls, Is.EqualTo(1));
        }
    }

    /// <summary>Un pago de cambio aceptado solo crea un período futuro y no se aplica dos veces.</summary>
    [Test]
    public async Task Payment_verified_of_change_program_one_time()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = DateTime.UtcNow.AddDays(-10);
        var end = start.AddDays(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var order = await service.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Annual, true, 390, Guid.NewGuid()));
        Assert.That((await service.AcceptChangeAsync(1, owner, order.Value.PublicId, new ChangeAcceptanceRequest(true, order.Value))).Status, Is.True);
        var entity = await db.Set<SubscriptionOrder>().SingleAsync();
        var attempt = new PaymentAttempt { Order = entity, AcceptedBy = owner, AcceptedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(30) };
        var payment = new VerifiedPayment { PaymentAttempt = attempt, ProviderReference = "fake-payment", Amount = 390, Currency = "PEN", VerifiedAt = DateTime.UtcNow };
        db.Set<VerifiedPayment>().Add(payment);
        await db.SaveChangesAsync();
        var repository = new PaymentApplicationRepository(db);

        payment.RequiredReview = true;
        await db.SaveChangesAsync();
        Assert.That(await repository.ApplyChangeAsync(1, payment.Id, DateTime.UtcNow), Is.Null);
        payment.RequiredReview = false;
        await db.SaveChangesAsync();

        var applied = await repository.ApplyChangeAsync(1, payment.Id, DateTime.UtcNow);
        var repeated = await repository.ApplyChangeAsync(1, payment.Id, DateTime.UtcNow);
        Assert.That(applied, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(applied.Id, Is.EqualTo(repeated.Id));
            Assert.That(applied.Start, Is.EqualTo(end));
            Assert.That(current.EndDate, Is.EqualTo(end));
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(2));
        }
    }

    /// <summary>El historial permite recuperar la orden propia sin revelar otras cuentas.</summary>
    [Test]
    public async Task History_of_orders_is_isolated_and_reflects_the_payment()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        db.Set<SubscriptionOrder>().Add(new SubscriptionOrder { AccountId = 2, PlanId = 2, PlanCode = "BASIC", PlanName = "Básico", Cycle = "Monthly", Amount = 39, IdempotencyKey = Guid.NewGuid() });
        await db.SaveChangesAsync();
        var checkout = CreateCheckout(db, new FakeGateway());
        await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        await checkout.VerifyPaymentAsync(1, owner, order.Value.PublicId);

        var list = await CreateOrderService(db).ListAsync(1, owner, 1, 20);
        var foreign = await CreateOrderService(db).ListAsync(1, Guid.NewGuid(), 1, 20);
        var invalid = await CreateOrderService(db).ListAsync(1, owner, int.MaxValue, 100);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Status, Is.True);
            Assert.That(list.Value.Total, Is.EqualTo(1));
            Assert.That(list.Value.Items.Single().Order.PublicId, Is.EqualTo(order.Value.PublicId));
            Assert.That(list.Value.Items.Single().VerifiedPayment, Is.True);
            Assert.That(list.Value.Items.Single().ApplicationPending, Is.False);
            Assert.That(foreign.Status, Is.False);
            Assert.That(invalid.Status, Is.False);
        }
    }

    /// <summary>Una respuesta ambigua bloquea otro intento de la misma cuenta y evita enviar otra orden.</summary>
    [Test]
    public async Task A_attempt_ambiguous_prevents_prepare_other_order_of_the_account()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var orderService = CreateOrderService(db);
        var first = await orderService.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var second = await orderService.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { Failure = true };
        var service = CreateCheckout(db, gateway);

        var firstAttempt = await service.PrepareAsync(1, owner, first.Value.PublicId, Confirm(first.Value));
        var secondAttempt = await service.PrepareAsync(1, owner, second.Value.PublicId, Confirm(second.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstAttempt.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(secondAttempt.Status, Is.False);
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>La conciliación administrativa consulta al proveedor y nunca reenvía una orden ambigua.</summary>
    [Test]
    public async Task Reconciliation_administrative_verifies_reference_and_not_duplicates_charge()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { FailureAfterCreate = true };
        var checkout = CreateCheckout(db, gateway);
        Assert.That((await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value))).Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
        var audit = new FakeAudit();
        var service = new AdministrativeReconciliationService(new UserRepository(db), new PaymentAttemptRepository(db), audit, gateway, new FakeChargeGateway(), checkout, CreateCharges(db, new FakeChargeGateway()), TimeProvider.System);

        var incorrect = await service.ReconcileAsync(owner, Guid.NewGuid(), new AdministrativeReconciliationRequest("ord_test_123", "Revisión"));
        var incorrectReference = await service.ReconcileAsync(owner, order.Value.PublicId, new AdministrativeReconciliationRequest("ord_test_otra", "Revisión"));
        var first = await service.ReconcileAsync(owner, order.Value.PublicId, new AdministrativeReconciliationRequest("ord_test_123", "Revisión"));
        var repeated = await service.ReconcileAsync(owner, order.Value.PublicId, new AdministrativeReconciliationRequest("ord_test_123", "Revisión"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(incorrect.Status, Is.False);
            Assert.That(incorrectReference.Status, Is.False);
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Status, Is.True);
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That(audit.Records.Count(x => x.Action == "platform.payments.reconcile"), Is.EqualTo(3));
        }
    }

    /// <summary>Un cargo confirmado se registra una vez y no admite otro medio para la misma orden.</summary>
    [Test]
    public async Task Charge_tokenized_verified_active_plan_without_duplicate()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeChargeGateway();
        var service = CreateCharges(db, gateway);
        var request = new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms };

        var foreign = await service.CreateAsync(1, Guid.NewGuid(), order.Value.PublicId, request);
        var first = await service.CreateAsync(1, owner, order.Value.PublicId, request);
        var repeated = await service.CreateAsync(1, owner, order.Value.PublicId, request);
        var otherMethod = await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.Status, Is.False);
            Assert.That(first.Value.Payment.ApplicationPending, Is.False);
            Assert.That(repeated.Value.Payment.PublicId, Is.EqualTo(first.Value.Payment.PublicId));
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That(otherMethod.Status, Is.False);
        }
    }

    /// <summary>
    /// Con el contrato 3DS configurado, un desafío confirmado deja el intento en espera de autenticación sin cobrar; la
    /// continuación exige el mismo token y dispositivo, ocurre una sola vez y el pago se confirma consultando el cargo.
    /// </summary>
    [Test]
    public async Task Challenge_3_ds_allows_one_single_continuation_with_the_same_data()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeThreeDsChargeGateway();
        var service = CreateCharges(db, gateway);
        var orderId = order.Value.PublicId;
        const string device = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";
        var request = new TokenizedChargeRequest { Token = "tkn_test_ficticio", DeviceId = device, AcceptsTerms = true, Terms = Confirm(order.Value).Terms };
        static ChargeAuthenticationRequest Authentication(string token, string disp) => new() { Token = token, DeviceId = disp, Eci = "05", Xid = "eGlkZGVwcnVlYmE=", Cavv = "Y2F2dmRlcHJ1ZWJh", ProtocolVersion = "2.2.0", IdDirectoryServerTransaction = "9b1a2d3e-4f5a-4b7c-8d9e-0f1a2b3c4d5e" };

        var first = await service.CreateAsync(1, owner, orderId, request);
        var repeated = await service.CreateAsync(1, owner, orderId, request);
        var tokenOther = await service.ContinueAuthenticationAsync(1, owner, orderId, Authentication("tkn_test_otro", device));
        var otherDevice = await service.ContinueAuthenticationAsync(1, owner, orderId, Authentication("tkn_test_ficticio", "other-device"));
        var foreign = await service.ContinueAuthenticationAsync(1, Guid.NewGuid(), orderId, Authentication("tkn_test_ficticio", device));
        var withoutValues = await service.ContinueAuthenticationAsync(1, owner, orderId, new ChargeAuthenticationRequest { Token = "tkn_test_ficticio", DeviceId = device });
        var continued = await service.ContinueAuthenticationAsync(1, owner, orderId, Authentication("tkn_test_ficticio", device));
        var otherTime = await service.ContinueAuthenticationAsync(1, owner, orderId, Authentication("tkn_test_ficticio", device));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Status, Is.EqualTo(PaymentAttemptStatus.RequiresAuthentication));
            Assert.That(first.Value.Payment, Is.Null);
            Assert.That(repeated.Value.Status, Is.EqualTo(PaymentAttemptStatus.RequiresAuthentication));
            Assert.That(tokenOther.Status, Is.False);
            Assert.That(otherDevice.Status, Is.False);
            Assert.That(foreign.Status, Is.False);
            Assert.That(withoutValues.Status, Is.False);
            Assert.That(continued.Value.Payment, Is.Not.Null);
            Assert.That(otherTime.Value.Payment.PublicId, Is.EqualTo(continued.Value.Payment.PublicId));
            Assert.That(gateway.Creations, Is.EqualTo(1));
            Assert.That(gateway.Continuations, Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).AuthenticationFingerprint, Has.Length.EqualTo(64).And.Not.Contain("tkn_test"));
        }
    }

    /// <summary>
    /// Si se pierde la respuesta de la continuación, el intento queda incierto y no se reenvía; sin contrato 3DS
    /// configurado la continuación está deshabilitada y un desafío deja el intento incierto.
    /// </summary>
    [Test]
    public async Task Continuation_3_ds_uncertain_or_without_contract_not_charges_of_new()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var gateway = new FakeThreeDsChargeGateway { ContinuationFailure = true };
        var service = CreateCharges(db, gateway);
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        const string device = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";
        var authentication = new ChargeAuthenticationRequest { Token = "tkn_test_ficticio", DeviceId = device, Eci = "05", Xid = "eGlk", Cavv = "Y2F2dg==", ProtocolVersion = "2.2.0", IdDirectoryServerTransaction = "9b1a2d3e" };

        await service.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", DeviceId = device, AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        var lost = await service.ContinueAuthenticationAsync(1, owner, order.Value.PublicId, authentication);
        var retry = await service.ContinueAuthenticationAsync(1, owner, order.Value.PublicId, authentication);

        await using var dbOther = CreateContext();
        var otherOwner = PrepareData(dbOther);
        await dbOther.SaveChangesAsync();
        var withoutContract = new FakeThreeDsChargeGateway { ConfiguredContract = false };
        var otherService = CreateCharges(dbOther, withoutContract);
        var otherOrder = await CreateOrderService(dbOther).CreateAsync(1, otherOwner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var challengeWithoutContract = await otherService.CreateAsync(1, otherOwner, otherOrder.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", DeviceId = device, AcceptsTerms = true, Terms = Confirm(otherOrder.Value).Terms });
        var disabledContinuation = await otherService.ContinueAuthenticationAsync(1, otherOwner, otherOrder.Value.PublicId, authentication);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lost.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(retry.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(gateway.Continuations, Is.EqualTo(1));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(challengeWithoutContract.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(disabledContinuation.Status, Is.False);
            Assert.That(withoutContract.Continuations, Is.Zero);
        }
    }

    /// <summary>Si se pierde la respuesta del cargo no se reenvía el token.</summary>
    [Test]
    public async Task Charge_with_response_ambiguous_not_resends()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeChargeGateway { FailureAfterCreate = true };
        var service = CreateCharges(db, gateway);
        var request = new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms };

        var first = await service.CreateAsync(1, owner, order.Value.PublicId, request);
        var repeated = await service.CreateAsync(1, owner, order.Value.PublicId, request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(repeated.Value.Payment, Is.Null);
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una notificación verificada recupera un cargo cuya respuesta se perdió sin reenviarlo.</summary>
    [Test]
    public async Task Event_of_charge_recovers_response_lost_without_duplicate()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var chargeGateway = new FakeChargeGateway { FailureAfterCreate = true };
        var charges = CreateCharges(db, chargeGateway);
        await charges.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        var orderGateway = new FakeGateway();
        var processor = new PaymentEventProcessor(new FakeChargeEvent(), orderGateway, CreateCheckout(db, orderGateway), chargeGateway, charges);

        var first = await processor.ProcessAsync("evt_test_cargo");
        var repeated = await processor.ProcessAsync("evt_test_cargo");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Status, Is.True);
            Assert.That(chargeGateway.Calls, Is.EqualTo(1));
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).ProviderReference, Is.EqualTo("chr_test_123"));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una notificación de cargo en disputa no vincula ni aplica el pago.</summary>
    [Test]
    public async Task Event_of_charge_in_dispute_not_recovers_reference()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var chargeGateway = new FakeChargeGateway { FailureAfterCreate = true, InDispute = true };
        var charges = CreateCharges(db, chargeGateway);
        await charges.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        var orderGateway = new FakeGateway();

        var result = await new PaymentEventProcessor(new FakeChargeEvent(), orderGateway, CreateCheckout(db, orderGateway), chargeGateway, charges).ProcessAsync("evt_test_disputa");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).ProviderReference, Is.Null);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una reversión completa alcanza mejoras financiadas por crédito, sin bloquear períodos independientes.</summary>
    [TestCase(3900, true)]
    [TestCase(1000, false)]
    [TestCase(0, false)]
    public async Task Incident_affects_improvement_financed_with_credit(long returned, bool blocked)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var orderService = CreateOrderService(db);
        var order = await orderService.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeChargeGateway();
        var charges = CreateCharges(db, gateway);
        await charges.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        var source = await db.Set<SubscriptionPeriod>().SingleAsync();
        var orderImprovement = new SubscriptionOrder { AccountId = 1, PlanId = source.Subscription.PlanId, PlanCode = "PRO", PlanName = "Pro", Cycle = source.Cycle.ToString(), IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = false, ProposedCredit = 10 };
        var improvement = new SubscriptionPeriod { AccountId = 1, ChangeOrderWithoutCharge = orderImprovement, Subscription = new Subscription { AccountId = 1, PlanId = source.Subscription.PlanId, Status = SubscriptionStatus.Active, StartDate = source.Start.AddMinutes(1), EndDate = source.End }, PlanCode = "PRO", PlanName = "Pro", Currency = "PEN", Start = source.Start.AddMinutes(1), End = source.End };
        var independentOrder = new SubscriptionOrder { AccountId = 1, PlanId = source.Subscription.PlanId, PlanCode = "BASIC", PlanName = "Básico", Cycle = source.Cycle.ToString(), IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = true, ProposedCredit = 0 };
        var independent = new SubscriptionPeriod { AccountId = 1, ChangeOrderWithoutCharge = independentOrder, Subscription = new Subscription { AccountId = 1, PlanId = source.Subscription.PlanId, Status = SubscriptionStatus.Active, StartDate = source.End, EndDate = source.End.AddMonths(1) }, PlanCode = "BASIC", PlanName = "Básico", Currency = "PEN", Start = source.End, End = source.End.AddMonths(1) };
        db.AddRange(improvement, independent);
        await db.SaveChangesAsync();
        var secondOrder = new SubscriptionOrder { AccountId = 1, PlanId = source.Subscription.PlanId, PlanCode = "FULL", PlanName = "Full", Cycle = source.Cycle.ToString(), IdempotencyKey = Guid.NewGuid(), SourcePeriodId = improvement.Id, ChangeOnFinish = false, ProposedCredit = 5 };
        var secondImprovement = new SubscriptionPeriod { AccountId = 1, ChangeOrderWithoutCharge = secondOrder, Subscription = new Subscription { AccountId = 1, PlanId = source.Subscription.PlanId, Status = SubscriptionStatus.Active, StartDate = source.Start.AddMinutes(2), EndDate = source.End }, PlanCode = "FULL", PlanName = "Full", Currency = "PEN", Start = source.Start.AddMinutes(2), End = source.End };
        db.Add(secondImprovement);
        await db.SaveChangesAsync();
        gateway.UpdateCharge(gateway.Charge with { ReturnedCents = returned, CurrentCents = 3900 - returned });

        var applied = await new PaymentApplicationRepository(db).RegisterIncidentAsync(gateway.Charge, DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(applied, Is.True);
            Assert.That(source.BlockedByPayment, Is.EqualTo(blocked));
            Assert.That(improvement.BlockedByPayment, Is.EqualTo(blocked));
            Assert.That(secondImprovement.BlockedByPayment, Is.EqualTo(blocked));
            Assert.That(independent.BlockedByPayment, Is.False);
            Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(1, source.Id), Is.EqualTo(returned > 0));
            Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(1, improvement.Id), Is.EqualTo(returned > 0));
            Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(1, secondImprovement.Id), Is.EqualTo(returned > 0));
            Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(1, independent.Id), Is.False);
            Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(2, source.Id), Is.True);
        }

        if (returned == 1000)
        {
            var quoter = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System, new CouponRepository(db));
            var quote = await quoter.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(quote.Status, Is.False);
                Assert.That(quote.Message, Does.Contain("devolución"));
            }
        }
    }

    /// <summary>Una incidencia queda auditada; una devolución total o disputa suspenden el plan.</summary>
    [TestCase(1000, false, false)]
    [TestCase(3900, false, true)]
    [TestCase(0, true, true)]
    public async Task Event_of_incident_records_without_duplicate(long returned, bool dispute, bool suspended)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var chargeGateway = new FakeChargeGateway();
        var charges = CreateCharges(db, chargeGateway);
        await charges.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        chargeGateway.UpdateCharge(chargeGateway.Charge with { ReturnedCents = returned, CurrentCents = 3900 - returned, InDispute = dispute });
        var orderGateway = new FakeGateway();
        var processor = new PaymentEventProcessor(new FakeChargeEvent(dispute ? "charge.update.succeeded" : "refund.creation.succeeded"), orderGateway, CreateCheckout(db, orderGateway), chargeGateway, charges);

        var first = await processor.ProcessAsync("evt_test_devolucion");
        var second = await processor.ProcessAsync("evt_test_devolucion");
        var subscriptions = new SubscriptionService(new SubscriptionRepository(db), new SecurityRepository(db), new FixedRequestLanguage(), TimeProvider.System);
        var status = await subscriptions.GetAsync(1);
        var issuance = await subscriptions.CanIssueAsync(1);
        var panel = await new PlatformPanelRepository(db).GetAsync(DateTime.UtcNow);
        var (items, total) = await new PlatformPanelRepository(db).ListIncidentsAsync(1, 20);
        var history = await CreateOrderService(db).ListAsync(1, owner, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(second.Status, Is.True);
            Assert.That((await db.Set<VerifiedPayment>().SingleAsync()).ReturnedCents, Is.EqualTo(returned));
            Assert.That((await db.Set<VerifiedPayment>().SingleAsync()).RequiredReview, Is.True);
            Assert.That((await db.Set<VerifiedPayment>().SingleAsync()).DisputeDetected, Is.EqualTo(dispute));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).BlockedByPayment, Is.EqualTo(suspended));
            Assert.That(status.Value.Status, Is.EqualTo(suspended ? SubscriptionStatus.Suspended : SubscriptionStatus.Active));
            Assert.That(issuance.Status, Is.EqualTo(!suspended));
            Assert.That(panel.Suspended, Is.EqualTo(suspended ? 1 : 0));
            Assert.That(total, Is.EqualTo(1));
            Assert.That(items.Single().ReturnedCents, Is.EqualTo(returned));
            Assert.That(history.Value.Items.Single().PaymentIncident.ReturnedAmount, Is.EqualTo(returned / 100m));
            Assert.That(history.Value.Items.Single().PaymentIncident.DisputeDetected, Is.EqualTo(dispute));
            Assert.That(history.Value.Items.Single().PaymentIncident.RequiredReview, Is.True);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.payments.incident"), Is.EqualTo(1));
        }

        var payment = await db.Set<VerifiedPayment>().SingleAsync();
        var application = new PaymentApplicationRepository(db);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await application.RegisterReviewAsync(payment.PublicId, 1, "Revisado con el proveedor", DateTime.UtcNow), Is.True);
            Assert.That(await processor.ProcessAsync("evt_test_devolucion"), Is.Not.Null);
            Assert.That(payment.RequiredReview, Is.False);
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).BlockedByPayment, Is.EqualTo(suspended));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.payments.incident.review"), Is.EqualTo(1));
        }

        if (!dispute)
        {
            chargeGateway.UpdateCharge(chargeGateway.Charge with { InDispute = true });
            await processor.ProcessAsync("evt_test_disputa_nueva");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(payment.RequiredReview, Is.True);
                Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).BlockedByPayment, Is.True);
            }
        }
    }

    /// <summary>Una reversión permanece visible tanto en el cargo consultado como en el historial de órdenes.</summary>
    [Test]
    public async Task Reversion_of_charge_sample_to_query_and_list()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeChargeGateway();
        var charges = CreateCharges(db, gateway);
        await charges.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });
        gateway.UpdateCharge(gateway.Charge with { Captured = false });
        Assert.That((await charges.ProcessIncidentAsync(gateway.Charge)).Status, Is.True);

        var detail = await charges.QueryAsync(1, owner, order.Value.PublicId);
        var history = await CreateOrderService(db).ListAsync(1, owner, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(detail.Value.Payment.ReversalDetected, Is.True);
            Assert.That(detail.Value.Payment.RequiredReview, Is.True);
            Assert.That(history.Value.Items.Single().PaymentIncident.ReversalDetected, Is.True);
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).BlockedByPayment, Is.True);
        }
    }

    /// <summary>Un cargo disputado nunca activa el plan automáticamente.</summary>
    [Test]
    public async Task Charge_in_dispute_not_active_plan()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCharges(db, new FakeChargeGateway { InDispute = true });

        var result = await service.CreateAsync(1, owner, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(order.Value).Terms });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Payment, Is.Null);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una respuesta tardía no debe sobrescribir una referencia recuperada durante la preparación.</summary>
    [Test]
    public async Task Event_during_preparation_not_is_overwritten_by_response_late()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var record = await db.Set<SubscriptionOrder>().SingleAsync(x => x.PublicId == order.Value.PublicId);
        var repo = new PaymentAttemptRepository(db);
        var attempt = new PaymentAttempt { SubscriptionOrderId = record.Id, Status = PaymentAttemptStatus.Preparing, AcceptedBy = owner, AcceptedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddHours(1) };
        await repo.ReserveAsync(1, attempt);
        var checkout = CreateCheckout(db, new FakeGateway());

        var eventItem = await checkout.ProcessQueriedOrderAsync(new GatewayOrder("ord_test_123", 3900, "PEN", order.Value.PublicId.ToString("N"), "pending"));
        var final = await repo.FinishPreparationAsync(attempt.Id, null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(eventItem.Status, Is.True);
            Assert.That(final.Status, Is.EqualTo(PaymentAttemptStatus.Prepared));
            Assert.That(final.ProviderReference, Is.EqualTo("ord_test_123"));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un evento pendiente recupera una referencia perdida sin crear otra orden ni activar el plan.</summary>
    [Test]
    public async Task Event_recovers_reference_ambiguous_and_applies_only_when_pays()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { FailureAfterCreate = true, StatusQuery = "pending" };
        var checkout = CreateCheckout(db, gateway);
        await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var processor = new PaymentEventProcessor(gateway, gateway, checkout);

        var pending = await processor.ProcessAsync("evt_test_pendiente");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pending.Status, Is.True);
            Assert.That(pending.Value, Is.False);
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).ProviderReference, Is.EqualTo("ord_test_123"));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
        gateway.StatusQuery = "paid";
        var paid = await processor.ProcessAsync("evt_test_pagado");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(paid.Status, Is.True);
            Assert.That(paid.Value, Is.True);
            Assert.That(gateway.Calls, Is.EqualTo(1));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una orden externa con importe incorrecto no se vincula al intento ambiguo.</summary>
    [Test]
    public async Task Event_with_amount_different_not_recovers_reference()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { FailureAfterCreate = true, StatusQuery = "pending", AlterAmountOnQuery = true };
        var checkout = CreateCheckout(db, gateway);
        await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        var result = await new PaymentEventProcessor(gateway, gateway, checkout).ProcessAsync("evt_test_incorrecto");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).ProviderReference, Is.Null);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un evento consultado al proveedor solo aplica el pago una vez.</summary>
    [Test]
    public async Task Event_of_payment_verified_is_idempotent()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway();
        var checkout = CreateCheckout(db, gateway);
        await checkout.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));
        var processor = new PaymentEventProcessor(gateway, gateway, checkout);

        var invalid = await processor.ProcessAsync("evt_live_ficticio");
        var first = await processor.ProcessAsync("evt_test_ficticio");
        var repeated = await processor.ProcessAsync("evt_test_ficticio");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid.Status, Is.False);
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Status, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una referencia ambigua solo se vincula si el proveedor confirma el pago y los datos de la orden.</summary>
    [Test]
    public async Task Reconciles_payment_ambiguous_only_after_verify_with_the_provider()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var gateway = new FakeGateway { FailureAfterCreate = true };
        var service = CreateCheckout(db, gateway);
        await service.PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value));

        var foreign = await service.ReconcileAsync(1, Guid.NewGuid(), order.Value.PublicId, new PaymentReconciliationRequest("ord_test_123"));
        var incorrect = await service.ReconcileAsync(1, owner, order.Value.PublicId, new PaymentReconciliationRequest("ord_test_otra"));
        var first = await service.ReconcileAsync(1, owner, order.Value.PublicId, new PaymentReconciliationRequest("ord_test_123"));
        var repeated = await service.ReconcileAsync(1, owner, order.Value.PublicId, new PaymentReconciliationRequest("ord_test_123"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.Status, Is.False);
            Assert.That(incorrect.Status, Is.False);
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Value.PublicId, Is.EqualTo(first.Value.PublicId));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>Una confirmación distinta no debe reservar un intento ni llamar a la pasarela.</summary>
    [Test]
    public async Task Checkout_rejects_terms_different_or_without_acceptance()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var service = CreateCheckout(db, new FakeGateway());
        var request = Confirm(order.Value);

        var notAccepted = await service.PrepareAsync(1, owner, order.Value.PublicId, request with { AcceptsTerms = false });
        var altered = await service.PrepareAsync(1, owner, order.Value.PublicId, request with { Terms = request.Terms with { Amount = 1 } });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notAccepted.Status, Is.False);
            Assert.That(altered.Status, Is.False);
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
        }
    }
}