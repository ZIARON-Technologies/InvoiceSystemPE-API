using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.TestDoubles;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Comprueba la vigencia y el cupo usando los repositorios de suscripción reales.</summary>
[TestFixture]
public sealed class SubscriptionValidityTests
{
    private sealed class MutableClock(DateTimeOffset value) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return value;
        }
    }

    /// <summary>El mes cambia a las cinco UTC, medianoche de Perú.</summary>
    [TestCase("2026-12-01T04:59:59Z", "2026-11-01T05:00:00Z", "2026-12-01T05:00:00Z")]
    [TestCase("2026-12-01T05:00:00Z", "2026-12-01T05:00:00Z", "2027-01-01T05:00:00Z")]
    public void Month_of_installment_respects_midnight_peruvian(string instant, string start, string end)
    {
        var clock = new MutableClock(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture));
        var (fromUtc, untilUtc) = PeruTime.CurrentMonthUtc(clock);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fromUtc, Is.EqualTo(DateTimeOffset.Parse(start, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime));
            Assert.That(untilUtc, Is.EqualTo(DateTimeOffset.Parse(end, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime));
        }
    }

    /// <summary>Una guía registrada también consume el cupo mensual de documentos de la cuenta.</summary>
    [Test]
    public async Task Despatch_advice_registered_consume_quota_monthly()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        await using var db = new AppDbContext(options, currentCompany);
        PreparePlan(db, SubscriptionStatus.Active, Now.UtcDateTime.AddDays(1));
        db.Plans.Local.Single().MaxMonthlyDocuments = 1;
        db.DespatchAdvices.Add(new DespatchAdvice { CompanyId = 1, IssueDate = Now.UtcDateTime });
        await db.SaveChangesAsync();

        var instant = new DateTimeOffset((await db.DespatchAdvices.SingleAsync()).CreatedAt, TimeSpan.Zero);
        var subscription = db.Subscriptions.Local.Single();
        subscription.StartDate = instant.UtcDateTime.AddDays(-1);
        subscription.EndDate = instant.UtcDateTime.AddDays(1);
        await db.SaveChangesAsync();
        var clock = new MutableClock(instant);
        var service = new SubscriptionService(new SubscriptionRepository(db, clock), new SecurityRepository(db), new FixedRequestLanguage(), clock);
        Assert.That((await service.CanIssueAsync(1)).Status, Is.False);
    }

    /// <summary>Un estado desconocido nunca habilita operaciones sujetas a suscripción.</summary>
    [Test]
    public async Task Status_unknown_not_enables_operations()
    {
        await using var db = CreateContext();
        PreparePlan(db, (SubscriptionStatus)250, Now.UtcDateTime.AddDays(1));
        await db.SaveChangesAsync();
        var service = CreateService(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.CanIssueAsync(1)).Status, Is.False);
            Assert.That((await service.CanUseApiAsync(1)).Status, Is.False);
            Assert.That((await service.CanCreateCompanyAsync(1)).Status, Is.False);
            Assert.That((await service.CanAddUserAsync(1, null)).Status, Is.False);
        }
        var (items, _) = await new PlatformPanelRepository(db).ListAccountsAsync(null, null, null, 1, 20, Now.UtcDateTime);
        Assert.That(items.Single().Status, Is.EqualTo(PlatformAccountStatus.Unknown));
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }

    /// <summary>El período de prueba nunca habilita integraciones aunque el catálogo esté mal configurado.</summary>
    [TestCase(SubscriptionStatus.Test, false)]
    [TestCase(SubscriptionStatus.Active, true)]
    public async Task Access_api_respects_the_prohibition_of_plan_of_test(SubscriptionStatus status, bool allowed)
    {
        await using var db = CreateContext();
        PreparePlan(db, status, Now.UtcDateTime.AddDays(1));
        await db.SaveChangesAsync();
        var service = CreateService(db);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.CanUseApiAsync(1)).Status, Is.EqualTo(allowed));
            Assert.That((await service.GetAsync(1)).Value.AllowsApi, Is.EqualTo(allowed));
        }
    }

    /// <summary>El cupo de prueba incluye documentos del mes anterior y no vuelve a cero al cambiar de mes.</summary>
    [Test]
    public async Task Limit_of_test_account_documents_of_all_the_period()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var company = new CurrentCompany();
        company.Set(1);
        await using var db = new AppDbContext(options, company);
        PreparePlan(db, SubscriptionStatus.Test, Now.UtcDateTime.AddDays(1));
        db.DespatchAdvices.Add(new DespatchAdvice { CompanyId = 1 });
        await db.SaveChangesAsync();
        var created = (await db.DespatchAdvices.SingleAsync()).CreatedAt;
        var monthNext = new DateTime(created.Year, created.Month, 1, 5, 0, 0, DateTimeKind.Utc).AddMonths(1).AddDays(1);
        var subscription = db.Subscriptions.Local.Single();
        subscription.StartDate = created.AddDays(-1);
        subscription.TestEnd = monthNext.AddDays(1);
        subscription.DocumentTestLimit = 1;
        await db.SaveChangesAsync();
        var clock = new MutableClock(new DateTimeOffset(monthNext));
        var service = new SubscriptionService(new SubscriptionRepository(db, clock), new SecurityRepository(db), new FixedRequestLanguage(), clock);
        var status = await service.GetAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status.Value.UsedMonthDocuments, Is.Zero);
            Assert.That(status.Value.UsedTestDocuments, Is.EqualTo(1));
            Assert.That(status.Value.DocumentTestLimit, Is.EqualTo(1));
            Assert.That((await service.CanIssueAsync(1)).Status, Is.False);
        }
    }

    /// <summary>Una prueba sin vencimiento no habilita operaciones ni aparece vigente en el panel.</summary>
    [Test]
    public async Task Test_without_date_of_end_not_concede_access_undefined()
    {
        await using var db = CreateContext();
        PreparePlan(db, SubscriptionStatus.Test, Now.UtcDateTime.AddDays(1));
        db.Subscriptions.Local.Single().TestEnd = null;
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var panel = new PlatformPanelRepository(db);
        var (accounts, _) = await panel.ListAccountsAsync(null, null, null, 1, 20, Now.UtcDateTime);
        var summary = await panel.GetAsync(Now.UtcDateTime);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.GetAsync(1)).Value.Status, Is.EqualTo(SubscriptionStatus.Expired));
            Assert.That((await service.CanIssueAsync(1)).Status, Is.False);
            Assert.That((await service.CanCreateCompanyAsync(1)).Status, Is.False);
            Assert.That(accounts.Single().Status, Is.EqualTo(PlatformAccountStatus.Expired));
            Assert.That(summary.InTest, Is.Zero);
            Assert.That(summary.Expired, Is.EqualTo(1));
        }
    }

    /// <summary>Una suscripción pagada deja de habilitar API y emisión al llegar su fecha de fin.</summary>
    [Test]
    public async Task Plan_paid_expired_prevents_issue_and_use_api()
    {
        await using var db = CreateContext();
        PreparePlan(db, SubscriptionStatus.Active, Now.UtcDateTime);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var plan = await service.GetAsync(1);
        var issuance = await service.CanIssueAsync(1);
        var api = await service.CanUseApiAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(plan.Value.Status, Is.EqualTo(SubscriptionStatus.Expired));
            Assert.That(issuance.Status, Is.False);
            Assert.That(api.Status, Is.False);
        }
    }

    /// <summary>Compartir un cupo existente no permite añadir accesos cuando la suscripción venció.</summary>
    [Test]
    public async Task User_that_already_occupies_quota_not_elude_expiration()
    {
        await using var db = CreateContext();
        PreparePlan(db, SubscriptionStatus.Test, Now.UtcDateTime);
        db.UserAccounts.Add(new AccountUser { AccountId = 1, UserId = 12 });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.CanAddUserAsync(1, 12);

        Assert.That(result.Status, Is.False);
    }

    /// <summary>Un usuario ya incluido puede recibir acceso adicional si el plan está vigente.</summary>
    [Test]
    public async Task User_already_included_can_use_other_access_with_plan_current()
    {
        await using var db = CreateContext();
        PreparePlan(db, SubscriptionStatus.Active, Now.UtcDateTime.AddDays(1));
        db.UserAccounts.Add(new AccountUser { AccountId = 1, UserId = 12 });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var included = await service.CanAddUserAsync(1, 12);
        var newItem = await service.CanAddUserAsync(1, 13);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(included.Status, Is.True);
            Assert.That(newItem.Status, Is.False);
        }
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var company = new CurrentCompany();
        company.Set(1);

        return new AppDbContext(options, company);
    }

    private static void PreparePlan(AppDbContext db, SubscriptionStatus status, DateTime end)
    {
        db.Accounts.Add(new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true });
        var plan = new SubscriptionPlan { Id = 1, Code = "PRO", Name = "Pro", Description = "Prueba", AllowsApi = true, MaxUsers = 1 };
        db.Plans.Add(plan);
        db.Companies.Add(new Company { Id = 1, AccountId = 1, Ruc = "20131312955", LegalName = "Empresa", Address = "Av. Prueba 123", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101" });
        db.Subscriptions.Add(new Subscription { AccountId = 1, PlanId = 1, Plan = plan, Status = status, StartDate = Now.UtcDateTime.AddDays(-30), TestEnd = status == SubscriptionStatus.Test ? end : null, EndDate = status == SubscriptionStatus.Active ? end : null });
    }

    private static SubscriptionService CreateService(AppDbContext db)
    {
        return new SubscriptionService(new SubscriptionRepository(db), new SecurityRepository(db), new FixedRequestLanguage(), new FixedClock());
    }
}