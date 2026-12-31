using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Cupones y promociones.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>Un voucher rechazado permite liberar el cupón sin eliminar la evidencia.</summary>
    [Test]
    public async Task Voucher_rejected_allows_release_coupon_and_recover_quota()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var orders = CreateOrderService(db);
        var request = new CouponOrderRequest("BASIC", BillingCycle.Monthly, "PROMO10", 39, 3.90m, Guid.NewGuid());
        var reserved = await orders.CreateWithCouponAsync(1, owner, request);
        Assert.That(reserved.Status, Is.True);
        var data = reserved.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        var storage = new FakeVoucherStore();
        var repo = new TransferVoucherRepository(db, storage);
        var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), orders, new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var voucher = await reception.RegisterAsync(1, owner, data.Order.PublicId, TestDestination, true, terms, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That((await orders.ReleaseCouponAsync(1, owner, data.Order.PublicId)).Status, Is.False);
        }
        var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, new VoucherResolutionRequest(false, "No se encontró el abono", null, null, null))).Status, Is.True);
            Assert.That((await orders.ReleaseCouponAsync(1, owner, data.Order.PublicId)).Status, Is.True);
            Assert.That((await orders.CreateWithCouponAsync(1, owner, request with { IdempotencyKey = Guid.NewGuid() })).Status, Is.True);
            Assert.That(await db.Set<TransferVoucher>().CountAsync(), Is.EqualTo(1));
            Assert.That(storage.Files, Has.Count.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.release"), Is.EqualTo(1));
        }
    }

    /// <summary>Una renovación totalmente cubierta se programa una sola vez sin registrar un pago.</summary>
    [Test]
    public async Task Renewal_fully_promo_program_without_charge()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var orders = CreateOrderService(db);
        var initial = await orders.CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "GRATIS", 39, 39, Guid.NewGuid()));
        var data = initial.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, owner, data.Order.PublicId, true, terms)).Status, Is.True);
        var renewal = await orders.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Monthly, true, 0, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewal.Status, Is.True);
            Assert.That(renewal.Value.PromoDiscount, Is.EqualTo(39));
            Assert.That((await orders.ApplyChangeWithoutChargeAsync(1, owner, renewal.Value.PublicId)).Status, Is.False);
            Assert.That((await orders.AcceptChangeAsync(1, owner, renewal.Value.PublicId, new ChangeAcceptanceRequest(true, renewal.Value))).Status, Is.True);
        }
        Assert.That((await orders.ApplyChangeWithoutChargeAsync(1, owner, renewal.Value.PublicId)).Status, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await orders.ApplyChangeWithoutChargeAsync(1, owner, renewal.Value.PublicId)).Status, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(2));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.renewal.without-charge"), Is.EqualTo(1));
        }
    }

    /// <summary>Un cupón que cubre el período completo se confirma sin inventar un pago.</summary>
    [Test]
    public async Task Coupon_total_active_period_without_payment_and_is_idempotent()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("GRATIS", 100, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var orders = CreateOrderService(db);
        var reserved = await orders.CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "GRATIS", 39, 39, Guid.NewGuid()));
        Assert.That(reserved.Status, Is.True);
        var data = reserved.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, owner, data.Order.PublicId, false, terms)).Status, Is.False);
            Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, owner, data.Order.PublicId, true, terms with { Amount = 1 })).Status, Is.False);
            Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, Guid.NewGuid(), data.Order.PublicId, true, terms)).Status, Is.False);
        }
        var validityOutside = await new PaymentApplicationRepository(db).ApplyCouponWithoutChargeAsync(1, data.Order.PublicId, owner, data.ReservationExpiresAt.Value.AddSeconds(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validityOutside, Is.Null);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
            Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, owner, data.Order.PublicId, true, terms)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await orders.ApplyCouponWithoutChargeAsync(1, owner, data.Order.PublicId, true, terms)).Status, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).ValueForCredit, Is.Zero);
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Applied));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
        }

        var quotes = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System, new CouponRepository(db));
        var quote = await quotes.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, true));
        Assert.That(quote.Status, Is.True);
        var renewal = await orders.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Monthly, true, quote.Value.ReferentialAmount, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewal.Status, Is.True);
            Assert.That((await orders.AcceptChangeAsync(1, owner, renewal.Value.PublicId, new ChangeAcceptanceRequest(true, renewal.Value))).Status, Is.True);
        }
        var checkout = CreateCheckout(db, new FakeGateway());
        Assert.That((await checkout.PrepareAsync(1, owner, renewal.Value.PublicId, Confirm(renewal.Value))).Status, Is.True);
        var payment = await checkout.VerifyPaymentAsync(1, owner, renewal.Value.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(payment.Status, Is.True);
            Assert.That(payment.Value.ApplicationPending, Is.False);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync(x => x.VerifiedPaymentId != null)).Amount, Is.EqualTo(39));
        }
        var initialPeriod = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.ChangeOrderWithoutChargeId != null);
        var renewedPeriod = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.VerifiedPaymentId != null);
        var history = new CouponRepository(db);
        var initialPromotion = await history.GetPeriodPromotionAsync(1, initialPeriod.Id);
        var renewedPromotion = await history.GetPeriodPromotionAsync(1, renewedPeriod.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(initialPromotion, Is.Not.Null);
            Assert.That(renewedPromotion, Is.EqualTo(initialPromotion));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewedPromotion.StartUtc, Is.EqualTo(initialPeriod.Start));
            Assert.That(await history.GetPeriodPromotionAsync(2, renewedPeriod.Id), Is.Null);
        }
    }

    /// <summary>Una transferencia con cupón se aplica únicamente tras revisión independiente del importe.</summary>
    [Test]
    public async Task Voucher_with_coupon_only_redeems_to_approve_amount_correct()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        db.Set<FinancialInstitution>().Add(new FinancialInstitution { Code = "BANCO1", Name = "Entidad de prueba" });
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var reserved = await CreateOrderService(db).CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reserved.Status, Is.True);
        var data = reserved.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        var storage = new FakeVoucherStore();
        var repo = new TransferVoucherRepository(db, storage);
        var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        byte[] image = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        Assert.That((await reception.RegisterAsync(1, owner, data.Order.PublicId, TestDestination, true, terms with { Coupon = terms.Coupon with { Discount = 1 } }, image)).Status, Is.False);
        var voucher = await reception.RegisterAsync(1, owner, data.Order.PublicId, TestDestination, true, terms, image);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Reserved));
        }
        var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
        var request = new VoucherResolutionRequest(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, request with { ConfirmedAmount = 39m })).Status, Is.False);
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, request)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, request)).Status, Is.False);
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Applied));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).ValueForCredit, Is.EqualTo(35.10m));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).CycleReferencePrice, Is.EqualTo(39m));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
        }
    }

    /// <summary>Un cupón se aplica solo después de confirmar el pago al proveedor.</summary>
    [Test]
    public async Task Checkout_with_coupon_confirms_payment_and_redeems_one_time()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var orders = CreateOrderService(db);
        var reserved = await orders.CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reserved.Status, Is.True);
        var data = reserved.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        var gateway = new FakeGateway { StatusQuery = "pending" };
        var checkout = CreateCheckout(db, gateway);
        var altered = new CheckoutRequest("+51999999999", true, terms with { Coupon = terms.Coupon with { Discount = 1 } });
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepareAsync(1, owner, data.Order.PublicId, altered)).Status, Is.False);
            Assert.That(gateway.Calls, Is.Zero);
            Assert.That((await checkout.PrepareAsync(1, owner, data.Order.PublicId, new CheckoutRequest("+51999999999", true, terms))).Status, Is.True);
            Assert.That((await checkout.VerifyPaymentAsync(1, owner, data.Order.PublicId)).Status, Is.False);
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Reserved));
        }
        gateway.StatusQuery = "paid";

        var payment = await checkout.VerifyPaymentAsync(1, owner, data.Order.PublicId);
        var repeated = await checkout.VerifyPaymentAsync(1, owner, data.Order.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(payment.Status, Is.True);
            Assert.That(payment.Value.Amount, Is.EqualTo(35.10m));
            Assert.That(payment.Value.ApplicationPending, Is.False);
            Assert.That(repeated.Value.PublicId, Is.EqualTo(payment.Value.PublicId));
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Applied));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).ValueForCredit, Is.EqualTo(35.10m));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).CycleReferencePrice, Is.EqualTo(39m));
            Assert.That(gateway.Calls, Is.EqualTo(1));
        }
        var history = await orders.ListAsync(1, owner, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Value.Items.Single().CouponStatus, Is.EqualTo(CouponRedemptionStatus.Applied));
            Assert.That(history.Value.Items.Single().Coupon, Is.EqualTo(terms.Coupon));
        }
    }

    /// <summary>El cargo tokenizado exige el desglose del cupón y aplica el descuento una sola vez.</summary>
    [Test]
    public async Task Charge_tokenized_with_coupon_valid_terms_and_redeems_one_time()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var reserved = await CreateOrderService(db).CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "PROMO10", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reserved.Status, Is.True);
        var data = reserved.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        var gateway = new FakeChargeGateway();
        var service = CreateCharges(db, gateway);
        var request = new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = terms with { Coupon = terms.Coupon with { Discount = 1 } } };
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.CreateAsync(1, owner, data.Order.PublicId, request)).Status, Is.False);
            Assert.That(gateway.Calls, Is.Zero);
        }
        request.Terms = terms;

        var first = await service.CreateAsync(1, owner, data.Order.PublicId, request);
        var repeated = await service.CreateAsync(1, owner, data.Order.PublicId, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(first.Value.Payment.Amount, Is.EqualTo(35.10m));
            Assert.That(first.Value.Payment.ApplicationPending, Is.False);
            Assert.That(repeated.Value.Payment.PublicId, Is.EqualTo(first.Value.Payment.PublicId));
            Assert.That((await db.Set<CouponRedemption>().SingleAsync()).Status, Is.EqualTo(CouponRedemptionStatus.Applied));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(1));
            Assert.That(gateway.Calls, Is.EqualTo(1));
        }
    }

    /// <summary>La reserva consume un cupo una sola vez y exige el desglose antes de cobrar.</summary>
    [Test]
    public async Task Reservation_of_coupon_is_idempotent_and_not_starts_charge()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var repo = new CouponRepository(db);
        var administration = new CouponService(repo, new UserRepository(db), TimeProvider.System);
        var coupon = new PromoCouponRequest("PROMO10", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId);
        Assert.That((await administration.CreateAsync(owner, coupon)).Status, Is.True);
        var service = CreateOrderService(db);
        var request = new CouponOrderRequest("BASIC", BillingCycle.Monthly, "PROMO10", 39m, 3.90m, Guid.NewGuid());

        var first = await service.CreateWithCouponAsync(1, owner, request);
        var repeated = await service.CreateWithCouponAsync(1, owner, request);
        var withoutQuota = await service.CreateWithCouponAsync(1, owner, request with { IdempotencyKey = Guid.NewGuid() });
        var different = await service.CreateWithCouponAsync(1, owner, request with { ExpectedDiscount = 1 });
        var foreign = await service.CreateWithCouponAsync(1, Guid.NewGuid(), request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(first.Value.Order.Amount, Is.EqualTo(35.10m));
            Assert.That(repeated.Value.Order.PublicId, Is.EqualTo(first.Value.Order.PublicId));
            Assert.That(withoutQuota.Status, Is.False);
            Assert.That(different.Status, Is.False);
            Assert.That(foreign.Status, Is.False);
            Assert.That(await db.Set<CouponRedemption>().CountAsync(), Is.EqualTo(1));
        }
        var normal = await service.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 35.10m, request.IdempotencyKey));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(normal.Status, Is.False);
            Assert.That((await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, first.Value.Order.PublicId, Confirm(first.Value.Order))).Status, Is.False);
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
            Assert.That((await service.ReleaseCouponAsync(1, Guid.NewGuid(), first.Value.Order.PublicId)).Status, Is.False);
            Assert.That((await service.ReleaseCouponAsync(1, owner, first.Value.Order.PublicId)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.ReleaseCouponAsync(1, owner, first.Value.Order.PublicId)).Status, Is.True);
            Assert.That((await service.CreateWithCouponAsync(1, owner, request)).Status, Is.False);
            Assert.That((await service.CreateWithCouponAsync(1, owner, request with { IdempotencyKey = Guid.NewGuid() })).Status, Is.True);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.release"), Is.EqualTo(1));
        }
        var pending = await db.Set<CouponRedemption>().SingleAsync(x => x.Status == CouponRedemptionStatus.Reserved);
        var pendingOrder = await db.Set<SubscriptionOrder>().SingleAsync(x => x.Id == pending.OrderId);
        db.Set<PaymentAttempt>().Add(new PaymentAttempt { SubscriptionOrderId = pendingOrder.Id, Status = PaymentAttemptStatus.UnknownResult, ExpiresAt = DateTime.UtcNow.AddMinutes(1) });
        await db.SaveChangesAsync();
        Assert.That((await service.ReleaseCouponAsync(1, owner, pendingOrder.PublicId)).Status, Is.False);
    }

    /// <summary>La cotización de cupón es referencial, respeta la cuenta y no consume cupos.</summary>
    [Test]
    public async Task Quote_of_coupon_respects_destination_validity_and_reservations()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        await db.SaveChangesAsync();
        var now = DateTime.UtcNow;
        var clock = new FixedClock(new DateTimeOffset(now));
        var repo = new CouponRepository(db);
        var administration = new CouponService(repo, new UserRepository(db), clock);
        var request = new PromoCouponRequest("PROMO10", 10, now.AddMinutes(-1), now.AddDays(1), null, 1, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId);
        Assert.That((await administration.CreateAsync(owner, request)).Status, Is.True);
        var service = new CouponQuoteService(CreateService(db), new SecurityRepository(db), repo, clock);
        var input = new CouponQuoteRequest("BASIC", BillingCycle.Monthly, "promo10");

        var result = await service.QueryAsync(1, owner, input);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.Discount, Is.EqualTo(3.90m));
            Assert.That(result.Value.Total, Is.EqualTo(35.10m));
            Assert.That(result.Value.IsReferential, Is.True);
            Assert.That((await service.QueryAsync(1, Guid.NewGuid(), input)).Status, Is.False);
            Assert.That((await service.QueryAsync(1, owner, input with { CouponCode = "NO-EXISTE" })).Status, Is.False);
            Assert.That(await db.Set<CouponRedemption>().CountAsync(), Is.Zero);
        }

        var partial = request with { Code = "PARCIAL", DurationMonths = null, DurationDays = 15, MaxUses = null };
        Assert.That((await administration.CreateAsync(owner, partial)).Status, Is.True);
        var partialSimulation = await service.QueryAsync(1, owner, input with { CouponCode = "PARCIAL" });
        var expectedDiscount = decimal.Round(39m * 0.10m * 15m / (decimal)(now.AddMonths(1) - now).TotalDays, 2, MidpointRounding.AwayFromZero);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(partialSimulation.Value.Discount, Is.EqualTo(expectedDiscount));
            Assert.That(partialSimulation.Value.ReferentialCoverageEnd, Is.EqualTo(now.AddDays(15)));
        }

        var coupon = await db.Set<PromoCoupon>().SingleAsync(x => x.Code == "PROMO10");
        var reservation = new CouponRedemption { CouponId = coupon.Id, AccountId = 1, OrderId = 123, Status = CouponRedemptionStatus.Reserved, ReservationExpiresAt = now.AddMinutes(-1), Percentage = 10, Discount = 3.90m };
        db.Set<CouponRedemption>().Add(reservation);
        await db.SaveChangesAsync();
        Assert.That((await service.QueryAsync(1, owner, input)).Status, Is.False);
        reservation.Status = CouponRedemptionStatus.Released;
        await db.SaveChangesAsync();
        Assert.That((await service.QueryAsync(1, owner, input)).Status, Is.True);
    }

    /// <summary>La configuración de cupones exige operador habilitado y no altera precios ni suscripciones.</summary>
    [Test]
    public async Task Coupon_configures_and_deactivates_without_apply_discount()
    {
        await using var db = CreateContext();
        var operatorId = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        await db.SaveChangesAsync();
        var service = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        var account = await db.Accounts.SingleAsync();
        var request = new PromoCouponRequest("  BIENVENIDA-10 ", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddDays(10), null, 2, 5, "BASIC", account.PublicId);
        Assert.That((await service.CreateAsync(operatorId, request)).Status, Is.False);
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.CreateAsync(operatorId, request with { DurationDays = 10 })).Status, Is.False);
            Assert.That((await service.CreateAsync(operatorId, request with { PlanCode = "TRIAL" })).Status, Is.False);
        }

        var created = await service.CreateAsync(operatorId, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Status, Is.True);
            Assert.That(created.Value.Code, Is.EqualTo("BIENVENIDA-10"));
            Assert.That((await service.CreateAsync(operatorId, request)).Status, Is.False);
            Assert.That((await CreateService(db).QueryAsync(1, operatorId, new PlanQuoteRequest("BASIC", BillingCycle.Monthly))).Value.ReferentialAmount, Is.EqualTo(39));
            Assert.That((await service.DeactivateAsync(operatorId, created.Value.PublicId)).Status, Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.DeactivateAsync(operatorId, created.Value.PublicId)).Status, Is.True);
            Assert.That((await service.ListAsync()).Value.Single().Active, Is.False);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.coupons.create"), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.coupons.deactivate"), Is.EqualTo(1));
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(1));
        }
    }

    /// <summary>La vigencia original limita descuentos en períodos posteriores, con prorrateo por tiempo real.</summary>
    [Test]
    public void Discount_in_periods_later_respects_validity_original()
    {
        var start = new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Utc);
        var second = start.AddMonths(1);
        var thirdParty = start.AddMonths(2);
        var fourth = start.AddMonths(3);
        var (discount, coverageEnd) = CouponDiscountCalculation.CalculatePeriod(10, null, 2, 39, start, second, thirdParty);
        var (discountExpired, _) = CouponDiscountCalculation.CalculatePeriod(10, null, 2, 39, start, thirdParty, fourth);
        var (discountPartial, _) = CouponDiscountCalculation.CalculatePeriod(10, 45, null, 39, start, second, thirdParty);
        var (discountPerpetual, _) = CouponDiscountCalculation.CalculatePeriod(10, null, null, 39, start, thirdParty, fourth);
        var (beforeDiscount, _) = CouponDiscountCalculation.CalculatePeriod(10, null, 2, 39, start, start.AddMonths(-2), start.AddMonths(-1));
        var (discountInitialPartial, _) = CouponDiscountCalculation.CalculatePeriod(10, null, 2, 39, start, start.AddDays(-10), start.AddDays(10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(discount, Is.EqualTo(3.90m));
            Assert.That(coverageEnd, Is.EqualTo(thirdParty));
            Assert.That(discountExpired, Is.Zero);
            Assert.That(discountPartial, Is.EqualTo(decimal.Round(3.90m * (decimal)(start.AddDays(45) - second).Ticks / (thirdParty - second).Ticks, 2, MidpointRounding.AwayFromZero)));
            Assert.That(discountPerpetual, Is.EqualTo(3.90m));
            Assert.That(beforeDiscount, Is.Zero);
            Assert.That(discountInitialPartial, Is.EqualTo(1.95m));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => CouponDiscountCalculation.CalculatePeriod(10, 1, 1, 39, start, second, thirdParty));
    }

    /// <summary>La vista previa de renovación conserva la vigencia original y no altera el plan.</summary>
    [TestCase("checkout")]
    [TestCase("charge")]
    [TestCase("voucher")]
    public async Task Renewal_promo_simulates_discount_of_second_month(string method)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 1, Code = PlatformPermissions.PaymentsConfigure });
        db.Users.Local.Single().MfaEnabled = true;
        db.Set<FinancialInstitution>().Add(new FinancialInstitution { Code = "BANCO1", Name = "Entidad de prueba" });
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var coupons = new CouponService(new CouponRepository(db), new UserRepository(db), TimeProvider.System);
        Assert.That((await coupons.CreateAsync(owner, new PromoCouponRequest("TRESMESES", 10, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(2), null, 3, 1, "BASIC", (await db.Accounts.SingleAsync()).PublicId))).Status, Is.True);
        var orders = CreateOrderService(db);
        var reservation = await orders.CreateWithCouponAsync(1, owner, new CouponOrderRequest("BASIC", BillingCycle.Monthly, "TRESMESES", 39, 3.90m, Guid.NewGuid()));
        Assert.That(reservation.Status, Is.True);
        var data = reservation.Value;
        var terms = Confirm(data.Order).Terms with { Coupon = new CouponTerms(data.CouponCode, data.Percentage, data.BasePrice, data.Discount, data.DurationDays, data.DurationMonths, data.ReservationExpiresAt) };
        var checkout = CreateCheckout(db, new FakeGateway());
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await checkout.PrepareAsync(1, owner, data.Order.PublicId, new CheckoutRequest("+51999999999", true, terms))).Status, Is.True);
            Assert.That((await checkout.VerifyPaymentAsync(1, owner, data.Order.PublicId)).Status, Is.True);
        }
        var changes = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System, new CouponRepository(db));
        var simulator = new PromoRenewalQuoteService(changes, new SecurityRepository(db), new SubscriptionRepository(db), new CouponRepository(db));
        var request = new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, true);

        var result = await simulator.QueryAsync(1, owner, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.Discount, Is.EqualTo(3.90m));
            Assert.That(result.Value.Total, Is.EqualTo(35.10m));
        }
        var quote = await changes.QueryAsync(1, owner, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(quote.Value.PromoDiscount, Is.EqualTo(3.90m));
            Assert.That(quote.Value.ConsumedNotCredit, Is.Zero);
            Assert.That(quote.Value.ReferentialAmount, Is.EqualTo(35.10m));
            Assert.That((await simulator.QueryAsync(1, Guid.NewGuid(), request)).Status, Is.False);
            Assert.That((await simulator.QueryAsync(1, owner, request with { Cycle = BillingCycle.Annual })).Status, Is.False);
        }
        var completePriceOrder = await orders.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Monthly, true, 39, Guid.NewGuid()));
        Assert.That(completePriceOrder.Status, Is.False);
        var promoOrder = await orders.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Monthly, true, 35.10m, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(promoOrder.Status, Is.True);
            Assert.That(promoOrder.Value.PromoDiscount, Is.EqualTo(3.90m));
            Assert.That((await orders.AcceptChangeAsync(1, owner, promoOrder.Value.PublicId, new ChangeAcceptanceRequest(true, promoOrder.Value))).Status, Is.True);
        }
        if (method == "checkout")
        {
            var renewalCheckout = CreateCheckout(db, new FakeGateway { Reference = "ord_test_renovacion" });
            Assert.That((await renewalCheckout.PrepareAsync(1, owner, promoOrder.Value.PublicId, Confirm(promoOrder.Value))).Status, Is.True);
            var renewalPayment = await renewalCheckout.VerifyPaymentAsync(1, owner, promoOrder.Value.PublicId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renewalPayment.Status, Is.True);
                Assert.That(renewalPayment.Value.ApplicationPending, Is.False);
            }
        }
        else if (method == "charge")
        {
            var charge = await CreateCharges(db, new FakeChargeGateway()).CreateAsync(1, owner, promoOrder.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(promoOrder.Value).Terms });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(charge.Status, Is.True);
                Assert.That(charge.Value.Payment.ApplicationPending, Is.False);
            }
        }
        else
        {
            var storage = new FakeVoucherStore();
            var repo = new TransferVoucherRepository(db, storage);
            var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), orders, new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
            var voucher = await reception.RegisterAsync(1, owner, promoOrder.Value.PublicId, TestDestination, true, Confirm(promoOrder.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
            Assert.That(voucher.Status, Is.True);
            var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
            var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, new VoucherResolutionRequest(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 35.10m))).Status, Is.True);
        }
        Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(2));
        var newPeriod = await db.Set<SubscriptionPeriod>().OrderByDescending(x => x.Start).FirstAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newPeriod.ValueForCredit, Is.EqualTo(35.10m));
            Assert.That(newPeriod.CycleReferencePrice, Is.EqualTo(39m));
        }
    }
}