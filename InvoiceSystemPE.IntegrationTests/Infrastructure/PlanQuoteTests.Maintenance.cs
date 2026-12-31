using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Búsqueda de personas para permisos de plataforma, rehabilitación de períodos y reservas de cupón vencidas.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>La búsqueda por correo normaliza el texto, muestra solo permisos vigentes y queda auditada.</summary>
    [Test]
    public async Task Search_by_email_sample_permissions_current_and_remains_audited()
    {
        await using var db = CreateContext();
        var admin = PrepareData(db);
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsQuery });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve, ExpiresAt = DateTime.UtcNow.AddMinutes(-1) });
        await db.SaveChangesAsync();
        var service = new PlatformPermissionService(new PlatformPermissionRepository(db), TimeProvider.System);

        var found = await service.SearchAsync(admin, new PlatformUserSearchRequest("  OPERADOR@example.invalid "));
        var nonexistent = await service.SearchAsync(admin, new PlatformUserSearchRequest("nadie@example.invalid"));
        var invalid = await service.SearchAsync(admin, new PlatformUserSearchRequest("no-at-sign"));
        var assigned = await service.ListAssignedAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(found.Status, Is.True);
            Assert.That(found.Value.Name, Is.EqualTo("Operador Prueba"));
            Assert.That(found.Value.Permissions.Select(x => x.Code), Is.EqualTo([PlatformPermissions.PaymentsQuery]));
            Assert.That(nonexistent.HttpStatusCode, Is.EqualTo(404));
            Assert.That(invalid.HttpStatusCode, Is.EqualTo(400));
            Assert.That(assigned.Value.Single().Email, Is.EqualTo("operador@example.invalid"));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.permissions.search"), Is.EqualTo(2));
        }
    }

    /// <summary>Solo se rehabilitan períodos vigentes bloqueados; una segunda vez ya no hay nada que rehabilitar.</summary>
    [Test]
    public async Task Reinstatement_lifts_only_locks_current_and_remains_audited()
    {
        await using var db = CreateContext();
        PrepareData(db);
        db.Subscriptions.Add(new Subscription { Id = 2, AccountId = 1, PlanId = 2, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-40), EndDate = DateTime.UtcNow.AddDays(-10) });
        db.Set<SubscriptionPeriod>().AddRange(
            new SubscriptionPeriod { Id = 1, AccountId = 1, SubscriptionId = 1, PlanCode = "BASIC", PlanName = "Básico", Currency = "PEN", Amount = 39, BlockedByPayment = true, Start = DateTime.UtcNow.AddDays(-5), End = DateTime.UtcNow.AddDays(25) },
            new SubscriptionPeriod { Id = 2, AccountId = 1, SubscriptionId = 2, PlanCode = "BASIC", PlanName = "Básico", Currency = "PEN", Amount = 39, BlockedByPayment = true, Start = DateTime.UtcNow.AddDays(-40), End = DateTime.UtcNow.AddDays(-10) });
        await db.SaveChangesAsync();
        var account = (await db.Accounts.SingleAsync()).PublicId;
        var repository = new PaymentApplicationRepository(db);

        var first = await repository.ReinstatePeriodsAsync(account, 1, "Disputa resuelta a favor", DateTime.UtcNow);
        var second = await repository.ReinstatePeriodsAsync(account, 1, "Repetida", DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.Zero);
            Assert.That(await db.Set<SubscriptionPeriod>().Where(x => x.BlockedByPayment).Select(x => x.Id).ToListAsync(), Is.EqualTo(new long[] { 2 }));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.periods.reinstate"), Is.EqualTo(1));
        }
    }

    /// <summary>Las reservas vencidas sin pagos en curso se liberan; las que tienen un intento abierto se conservan.</summary>
    [Test]
    public async Task Reservations_expired_without_payment_release()
    {
        await using var db = CreateContext();
        PrepareData(db);
        var coupon = new PromoCoupon { Id = 1, Code = "BIENVENIDA", Percentage = 20, ValidFrom = DateTime.UtcNow.AddDays(-10), MaxUses = 1 };
        var free = new SubscriptionOrder { Id = 1, AccountId = 1, PlanId = 2, PlanCode = "BASIC", PlanName = "Básico", Cycle = "Monthly", Amount = 31.2m };
        var withAttempt = new SubscriptionOrder { Id = 2, AccountId = 1, PlanId = 2, PlanCode = "BASIC", PlanName = "Básico", Cycle = "Monthly", Amount = 31.2m };
        var current = new SubscriptionOrder { Id = 3, AccountId = 1, PlanId = 2, PlanCode = "BASIC", PlanName = "Básico", Cycle = "Monthly", Amount = 31.2m };
        db.Set<PromoCoupon>().Add(coupon);
        db.Set<SubscriptionOrder>().AddRange(free, withAttempt, current);
        db.Set<CouponRedemption>().AddRange(
            new CouponRedemption { Id = 1, Coupon = coupon, AccountId = 1, Order = free, Status = CouponRedemptionStatus.Reserved, ReservationExpiresAt = DateTime.UtcNow.AddHours(-2) },
            new CouponRedemption { Id = 2, Coupon = coupon, AccountId = 1, Order = withAttempt, Status = CouponRedemptionStatus.Reserved, ReservationExpiresAt = DateTime.UtcNow.AddHours(-2) },
            new CouponRedemption { Id = 3, Coupon = coupon, AccountId = 1, Order = current, Status = CouponRedemptionStatus.Reserved, ReservationExpiresAt = DateTime.UtcNow.AddMinutes(-10) });
        db.Set<PaymentAttempt>().Add(new PaymentAttempt { SubscriptionOrderId = 2, Status = PaymentAttemptStatus.Prepared, ExpiresAt = DateTime.UtcNow.AddHours(-2) });
        await db.SaveChangesAsync();

        var releasedItems = await new CouponReservationService(new CouponRepository(db), TimeProvider.System).ReleaseExpiredAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(releasedItems, Is.EqualTo(1));
            Assert.That(await db.Set<CouponRedemption>().Where(x => x.Status == CouponRedemptionStatus.Released).Select(x => x.Id).ToListAsync(), Is.EqualTo(new long[] { 1 }));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.release-expired"), Is.EqualTo(1));
        }
    }

    /// <summary>Las tendencias reparten altas, primeras contrataciones, vencimientos y cobros por mes de Perú.</summary>
    [Test]
    public async Task Trends_group_by_month_of_peru()
    {
        await using var db = CreateContext();
        PrepareData(db);
        var now = DateTime.UtcNow;
        db.Set<SubscriptionPeriod>().Add(new SubscriptionPeriod { Id = 1, AccountId = 1, SubscriptionId = 1, PlanCode = "BASIC", PlanName = "Básico", Currency = "PEN", Amount = 39, Start = now.AddDays(-40), End = now.AddDays(-10) });
        db.Set<VerifiedPayment>().Add(new VerifiedPayment { PaymentAttemptId = 99, ProviderReference = "REF-1", Amount = 39, Currency = "PEN", VerifiedAt = now.AddDays(-40), ReturnedCents = 900 });
        await db.SaveChangesAsync();

        var trends = await new PlatformPanelRepository(db).TrendsAsync(3, now);

        var currentMonth = now.AddHours(-5);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(trends, Has.Count.EqualTo(3));
            Assert.That((trends[^1].Year, trends[^1].Month), Is.EqualTo((currentMonth.Year, currentMonth.Month)));
            Assert.That(trends.Sum(x => x.FirstSubscriptions), Is.EqualTo(1));
            Assert.That(trends.Sum(x => x.ExpiredWithoutRenew), Is.EqualTo(1));
            Assert.That(trends.Sum(x => x.AppliedPeriods), Is.EqualTo(1));
            Assert.That(trends.Sum(x => x.PeriodAmount), Is.EqualTo(39));
            Assert.That(trends.Sum(x => x.GatewayCharged), Is.EqualTo(30));
        }
    }
}