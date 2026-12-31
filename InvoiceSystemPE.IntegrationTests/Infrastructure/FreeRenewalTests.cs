using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica renovaciones cubiertas por una promoción sin pagos ficticios.</summary>
[TestFixture]
public sealed class FreeRenewalTests
{
    /// <summary>Dos procesos solo crean un período gratuito, sin registrar pagos.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Renewal_free_concurrent_is_unique_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var renewalSettings = new InvoiceSystemPE.Domain.Models.PaymentCardOptions { RenewalTermsVersion = "v1", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de prueba" };
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "titular@example.invalid", Active = true };
            var user = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var card = new PaymentCard { Account = account, Status = PaymentCardStatus.Active, ProtectedCustomer = "encrypted", ProtectedCard = "encrypted", Brand = "Visa", LastFour = "1234", IdempotencyKey = Guid.NewGuid(), AcceptedBy = user.PublicId, AcceptedAt = now, TermsVersion = "v1" };
            var sourceOrder = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid() };
            var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
            var source = new SubscriptionPeriod { Account = account, Subscription = subscription, ChangeOrderWithoutCharge = sourceOrder, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly, Currency = "PEN", Start = subscription.StartDate, End = subscription.EndDate.Value, MaxCompanies = plan.MaxCompanies, MaxUsers = plan.MaxUsers, MaxMonthlyDocuments = plan.MaxMonthlyDocuments, AllowsApi = plan.AllowsApi };
            var coupon = new PromoCoupon { Code = "GRATIS", Percentage = 100, DurationMonths = 3, ValidFrom = now.AddDays(-1) };
            var redemption = new CouponRedemption { Account = account, Order = sourceOrder, Coupon = coupon, Status = CouponRedemptionStatus.Applied, Percentage = 100, Discount = plan.MonthlyPrice };
            var authorization = new RenewalAuthorization { Account = account, PaymentCard = card, SubscriptionPeriod = source, PlanCode = plan.Code, Cycle = source.Cycle, Currency = "PEN", MaxAmount = plan.MonthlyPrice, TermsVersion = "v1", ConditionFingerprint = renewalSettings.RenewalConditionFingerprint(), AcceptedBy = user.PublicId, AcceptedAt = now };
            db.AddRange(card, source, redemption, authorization, new AccountUser { Account = account, User = user, IsOwner = true });
            await db.SaveChangesAsync();
            var reservation = await new RenewalReservationRepository(db, renewalSettings).ReserveAsync(authorization.PublicId, "v1", now, TimeSpan.FromDays(30));
            Assert.That(reservation, Is.Not.Null);
            Assert.That(reservation.Amount, Is.Zero);
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var results = await Task.WhenAll(new RenewalReservationRepository(first, renewalSettings).ApplyFreeAsync(reservation.PublicId, "v1", now), new RenewalReservationRepository(second, renewalSettings).ApplyFreeAsync(reservation.PublicId, "v1", now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0], Is.Not.Null);
                Assert.That(results[1].Id, Is.EqualTo(results[0].Id));
                Assert.That((await db.Set<RenewalAuthorization>().AsNoTracking().SingleAsync()).SubscriptionPeriodId, Is.EqualTo(results[0].Id));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.AccountId == account.Id), Is.EqualTo(2));
                Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Aplica una única renovación gratuita o la rechaza si la autorización fue revocada.</summary>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task Promotion_complete_not_creates_charge_and_respects_revocation(bool revoked, bool custom)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var renewalSettings = new InvoiceSystemPE.Domain.Models.PaymentCardOptions { RenewalTermsVersion = "v1", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de prueba" };
        var now = DateTime.UtcNow;
        var account = new Account { Id = 1, Active = true };
        var user = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Active = true };
        var plan = new SubscriptionPlan { Id = 1, Code = "BASIC", Name = "Básico", MonthlyPrice = 39, Active = true };
        var card = new PaymentCard { Account = account, Status = PaymentCardStatus.Active, ProtectedCard = "encrypted", IdempotencyKey = Guid.NewGuid() };
        var sourceOrder = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid() };
        var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddMonths(1) };
        var source = new SubscriptionPeriod { Account = account, Subscription = subscription, ChangeOrderWithoutCharge = sourceOrder, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly, Currency = "PEN", Start = subscription.StartDate, End = subscription.EndDate.Value };
        if (custom)
        {
            var request = new CustomPlanRequest { Account = account, RequestedBy = user.PublicId, IdempotencyKey = Guid.NewGuid() };
            source.CustomProposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, RenewalPrice = 39, Currency = "PEN", Cycle = source.Cycle, MaxCompanies = 5, AcceptedBy = user.PublicId, AcceptedAt = now.AddDays(-1) };
            source.MaxCompanies = 5;
        }
        var coupon = new PromoCoupon { Code = "GRATIS", Percentage = 100, DurationMonths = 3 };
        var redemption = new CouponRedemption { Account = account, Order = sourceOrder, Coupon = coupon, Status = CouponRedemptionStatus.Applied, Percentage = 100, Discount = 39 };
        var authorization = new RenewalAuthorization { Account = account, PaymentCard = card, SubscriptionPeriod = source, PlanCode = plan.Code, Cycle = source.Cycle, Currency = "PEN", MaxAmount = 39, TermsVersion = "v1", ConditionFingerprint = renewalSettings.RenewalConditionFingerprint(), AcceptedBy = user.PublicId, AcceptedAt = now.AddMinutes(-1) };
        db.AddRange(account, user, plan, card, source, redemption, authorization, new AccountUser { Account = account, User = user, IsOwner = true });
        await db.SaveChangesAsync();
        var repository = new RenewalReservationRepository(db, renewalSettings);
        var reservation = await repository.ReserveAsync(authorization.PublicId, "v1", now, TimeSpan.FromDays(31));
        Assert.That(reservation, Is.Not.Null);
        Assert.That(reservation.Amount, Is.Zero);
        if (revoked)
        {
            authorization.RevokedAt = now;
            await db.SaveChangesAsync();
        }

        var result = await repository.ApplyFreeAsync(reservation.PublicId, "v1", now);
        Assert.That(result is null, Is.EqualTo(revoked));
        if (!revoked)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await repository.ApplyFreeAsync(reservation.PublicId, "v1", now)).Id, Is.EqualTo(result.Id));
                Assert.That(result.Start, Is.EqualTo(source.End));
                Assert.That(result.CustomProposalId, Is.EqualTo(source.CustomProposalId));
                Assert.That(result.MaxCompanies, Is.EqualTo(source.MaxCompanies));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(2));
                Assert.That((await db.Set<RenewalAuthorization>().AsNoTracking().SingleAsync()).SubscriptionPeriodId, Is.EqualTo(result.Id));
            }
            var next = await repository.ReserveAsync(authorization.PublicId, "v1", result.Start.AddMinutes(1), TimeSpan.FromDays(31));
            Assert.That(next, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(next.SourcePeriodId, Is.EqualTo(result.Id));
                Assert.That(next.Amount, Is.GreaterThanOrEqualTo(0).And.LessThan(plan.MonthlyPrice));
                Assert.That(reservation.SourcePeriodId, Is.EqualTo(source.Id));
            }
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }
}