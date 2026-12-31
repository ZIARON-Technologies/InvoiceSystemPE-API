using InvoiceSystemPE.Application.Integrations;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.TestDoubles;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>API keys, catálogo, panel y permisos de plataforma.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>La clave exige permisos explícitos, guarda un hash y conserva el aislamiento de empresa.</summary>
    [Test]
    public async Task Api_key_requires_permissions_and_only_delivery_the_secret_to_create()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var subscription = await db.Subscriptions.SingleAsync();
        subscription.Status = SubscriptionStatus.Active;
        subscription.StartDate = DateTime.UtcNow.AddMinutes(-1);
        subscription.EndDate = DateTime.UtcNow.AddDays(30);
        subscription.Plan.AllowsApi = true;
        await db.SaveChangesAsync();
        var hasher = new PasswordHasher();
        var security = new SecurityRepository(db);
        var service = new ApiKeyService(new ApiKeyRepository(db), security, new SubscriptionService(new SubscriptionRepository(db), security, new FixedRequestLanguage(), TimeProvider.System), hasher, TimeProvider.System, new CompanyRepository(db), new UserRepository(db), new FakeAuditClient());

        var withoutPermissions = await service.CreateAsync(1, owner, new ApiKeyRequest("Integración", ApiKeyEnvironment.Test, null));
        var created = await service.CreateAsync(1, owner, new ApiKeyRequest("Consulta", ApiKeyEnvironment.Test, null, true, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutPermissions.Status, Is.False);
            Assert.That(created.Status, Is.True);
            Assert.That(created.Value.ApiKey.AllowsQuery, Is.True);
            Assert.That(created.Value.ApiKey.AllowsIssuance, Is.False);
        }
        var stored = await db.ApiKeys.SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored.KeyHash, Is.Not.EqualTo(created.Value.Password));
            Assert.That(hasher.Verify(stored.KeyHash, created.Value.Password), Is.True);
        }
        var list = await service.ListAsync(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Status, Is.True);
            Assert.That(list.Value.Single().AllowsQuery, Is.True);
        }
        subscription.EndDate = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.ListAsync(1)).Status, Is.True);
            Assert.That((await service.CreateAsync(1, owner, new ApiKeyRequest("Otra", ApiKeyEnvironment.Test, null, true, false))).Status, Is.False);
            Assert.That((await service.RevokeAsync(2, owner, created.Value.ApiKey.PublicId)).Status, Is.False);
            Assert.That((await service.RevokeAsync(1, owner, created.Value.ApiKey.PublicId)).Status, Is.True);
            Assert.That((await db.ApiKeys.SingleAsync()).Revoked, Is.True);
            Assert.That(await db.Audits.CountAsync(x => (x.Action == "api-key.created" || x.Action == "api-key.revoked") && x.UserId == 1 && x.Ip == "203.0.113.7"), Is.EqualTo(2));
        }

        (await db.Users.SingleAsync()).Active = false;
        await db.SaveChangesAsync();
        Assert.That((await service.RevokeAsync(1, owner, created.Value.ApiKey.PublicId)).Status, Is.False);
    }

    /// <summary>El catálogo comercial exige MFA, conserva versiones y audita modificaciones.</summary>
    [Test]
    public async Task Catalog_of_plans_valid_version_and_protects_the_plan_of_test()
    {
        await using var db = CreateContext();
        var operatorId = PrepareData(db);
        await db.SaveChangesAsync();
        var operatorName = await db.Users.SingleAsync();
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = operatorName.Id, Code = PlatformPermissions.PaymentsConfigure });
        await db.SaveChangesAsync();
        var service = new CommercialPlanService(new CommercialPlanRepository(db), new UserRepository(db), new FixedTextService(), TimeProvider.System);
        var changes = new CommercialPlanChanges("Básico actualizado", "Para negocios", 45, 450, 1, 2, 1000, false, true, null);

        Assert.That((await service.UpdateAsync(operatorId, "BASIC", changes)).Status, Is.False);
        operatorName.MfaEnabled = true;
        await db.SaveChangesAsync();
        var previousOrder = await CreateOrderService(db).CreateAsync(1, operatorId, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(previousOrder.Status, Is.True);
            Assert.That((await service.UpdateAsync(operatorId, "BASIC", changes)).Status, Is.True);
        }
        Assert.That((await service.UpdateAsync(operatorId, "BASIC", changes)).Status, Is.False);
        var testWithApi = new CommercialPlanChanges("Prueba", "Conoce el sistema", 0, 0, 3, 2, 100, true, true, null);
        Assert.That((await service.UpdateAsync(operatorId, "TRIAL", testWithApi)).Status, Is.False);
        var plans = (await service.ListAsync()).Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(plans.Single(x => x.Code == "BASIC").MonthlyPrice, Is.EqualTo(45));
            Assert.That(plans.Single(x => x.Code == "BASIC").Version, Is.Not.Null);
            Assert.That((await db.Set<SubscriptionOrder>().SingleAsync()).Amount, Is.EqualTo(39));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.plans.update"), Is.EqualTo(1));
        }

        var version = plans.Single(x => x.Code == "BASIC").Version;
        var duplicates = new PlanBenefitChanges(version, ["Ventas", "ventas"]);
        Assert.That((await service.UpdateBenefitsAsync(operatorId, "BASIC", duplicates)).Status, Is.False);
        var benefits = new PlanBenefitChanges(version, [" Facturas ", "Reportes"]);
        Assert.That((await service.UpdateBenefitsAsync(operatorId, "BASIC", benefits)).Status, Is.True);
        Assert.That((await service.UpdateBenefitsAsync(operatorId, "BASIC", benefits)).Status, Is.False);
        var updated = (await service.ListAsync()).Value.Single(x => x.Code == "BASIC");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(updated.Benefits, Is.EqualTo(["Facturas", "Reportes"]));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.plans.benefits"), Is.EqualTo(1));
        }
    }

    /// <summary>El catálogo financiero conserva su código estable y audita altas y cambios.</summary>
    [Test]
    public async Task Catalog_financial_prevents_duplicates_and_keeps_code()
    {
        await using var db = CreateContext();
        var operatorName = PrepareData(db);
        await db.SaveChangesAsync();
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = (await db.Users.SingleAsync()).Id, Code = PlatformPermissions.PaymentsConfigure });
        await db.SaveChangesAsync();
        var service = new FinancialInstitutionService(new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), new UserRepository(db), TimeProvider.System);

        var created = await service.CreateAsync(operatorName, new FinancialInstitutionRequest("banco-1", "Entidad uno"));
        var repeated = await service.CreateAsync(operatorName, new FinancialInstitutionRequest("BANCO-1", "Otra entidad"));
        var updated = await service.UpdateAsync(operatorName, created.Value.PublicId, new FinancialInstitutionUpdate("Entidad renovada", false));
        var list = (await service.ListAsync()).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Status, Is.True);
            Assert.That(repeated.Status, Is.False);
            Assert.That(updated.Status, Is.True);
            Assert.That(list.Single(x => x.Code == "BANCO-1").Code, Is.EqualTo("BANCO-1"));
            Assert.That(list.Single(x => x.Code == "BANCO-1").Active, Is.False);
            Assert.That(await db.Audits.CountAsync(x => x.Action.StartsWith("platform.entities.")), Is.EqualTo(2));
        }
    }

    /// <summary>El panel considera solo períodos iniciados y distingue prueba, plan y vencimiento.</summary>
    [Test]
    public async Task Panel_of_platform_not_considers_future_as_current()
    {
        await using var db = CreateContext();
        var now = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
        var owner = PrepareData(db);
        db.Subscriptions.Local.Single().StartDate = now.AddMinutes(-1);
        db.Accounts.AddRange(
            new Account { Id = 2, Name = "Active", ContactEmail = "activa@example.invalid" },
            new Account { Id = 3, Name = "Expired", ContactEmail = "vencida@example.invalid" },
            new Account { Id = 4, Name = "Futura", ContactEmail = "futura@example.invalid" });
        db.Subscriptions.AddRange(
            new Subscription { AccountId = 2, PlanId = 2, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-10), EndDate = now.AddDays(20) },
            new Subscription { AccountId = 3, PlanId = 2, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-40), EndDate = now.AddDays(-10) },
            new Subscription { AccountId = 4, PlanId = 2, Status = SubscriptionStatus.Active, StartDate = now.AddDays(1), EndDate = now.AddDays(31) });
        db.Set<SubscriptionPeriod>().AddRange(
            new SubscriptionPeriod { AccountId = 2, SubscriptionId = 2, PlanCode = "BASE", PlanName = "Base", Currency = "PEN", Amount = 35, Start = now.AddDays(-1), End = now.AddDays(29) },
            new SubscriptionPeriod { AccountId = 4, SubscriptionId = 4, PlanCode = "BASE", PlanName = "Base", Currency = "PEN", Amount = 60, Start = now.AddDays(1), End = now.AddDays(31) });
        await db.SaveChangesAsync();
        var audit = new FakeAudit();
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();
        var panel = new PlatformPanelService(new PlatformPanelRepository(db), new UserRepository(db), audit, new FixedClock(new DateTimeOffset(now)), new PaymentApplicationRepository(db));

        var summary = await panel.GetAsync(owner);
        var future = await new SubscriptionRepository(db, new FixedClock(new DateTimeOffset(now))).CurrentAsync(4);
        var expiredItems = await panel.ListAccountsAsync(owner, null, PlatformAccountStatus.Expired, null, 1, 20);
        var next = await panel.ListAccountsAsync(owner, null, null, 25, 1, 20);
        var search = await panel.ListAccountsAsync(owner, "futura@", null, null, 1, 20);
        var invalidFilters = await panel.ListAccountsAsync(owner, null, null, 366, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.Value.ActiveAccounts, Is.EqualTo(4));
            Assert.That(summary.Value.InTest, Is.EqualTo(1));
            Assert.That(summary.Value.ActivePlans, Is.EqualTo(1));
            Assert.That(summary.Value.Expired, Is.EqualTo(1));
            Assert.That(summary.Value.WithoutSubscription, Is.EqualTo(1));
            Assert.That(summary.Value.MonthAppliedPeriods, Is.EqualTo(1));
            Assert.That(summary.Value.MonthAppliedPeriodAmount, Is.EqualTo(35m));
            Assert.That(future, Is.Null);
            Assert.That(expiredItems.Value.Items.Single().Name, Is.EqualTo("Expired"));
            Assert.That(next.Value.Items.Single().Name, Is.EqualTo("Active"));
            Assert.That(search.Value.Items.Single().Status, Is.EqualTo(PlatformAccountStatus.WithoutSubscription));
            Assert.That(invalidFilters.Status, Is.False);
            Assert.That(audit.Records.Count(x => x.Action == "platform.accounts.list"), Is.EqualTo(3));
            Assert.That(audit.Records.Count(x => x.Action == "platform.panel.query"), Is.EqualTo(1));
        }
    }

    /// <summary>El historial administrativo se pagina por cuenta y requiere un operador con MFA.</summary>
    [Test]
    public async Task History_of_periods_limits_to_the_account_and_audits()
    {
        await using var db = CreateContext();
        var operatorName = PrepareData(db);
        var account = db.Accounts.Local.Single();
        var other = new Account { Id = 2, Name = "Otra", ContactEmail = "otra@example.invalid" };
        db.Accounts.Add(other);
        var now = DateTime.UtcNow;
        db.Set<SubscriptionPeriod>().AddRange(
            new SubscriptionPeriod { AccountId = account.Id, SubscriptionId = 1, PlanCode = "BASIC", PlanName = "Básico", Currency = "PEN", Start = now.AddMonths(-1), End = now, Amount = 35 },
            new SubscriptionPeriod { AccountId = account.Id, SubscriptionId = 2, PlanCode = "PRO", PlanName = "Pro", Currency = "PEN", Start = now, End = now.AddMonths(1), Amount = 60 },
            new SubscriptionPeriod { AccountId = other.Id, SubscriptionId = 3, PlanCode = "OTRO", PlanName = "Otro", Currency = "PEN", Start = now, End = now.AddMonths(1), Amount = 99 });
        await db.SaveChangesAsync();
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();
        var audit = new FakeAudit();
        var panel = new PlatformPanelService(new PlatformPanelRepository(db), new UserRepository(db), audit, TimeProvider.System, new PaymentApplicationRepository(db));

        var payments = await panel.ListAccountPaymentsAsync(operatorName, account.PublicId, 1, 20);
        var nonexistentPayments = await panel.ListAccountPaymentsAsync(operatorName, Guid.NewGuid(), 1, 20);
        var first = await panel.ListAccountPeriodsAsync(operatorName, account.PublicId, 1, 1);
        var second = await panel.ListAccountPeriodsAsync(operatorName, account.PublicId, 2, 1);
        var nonexistent = await panel.ListAccountPeriodsAsync(operatorName, Guid.NewGuid(), 1, 20);
        var invalid = await panel.ListAccountPeriodsAsync(operatorName, account.PublicId, 0, 20);
        (await db.Users.SingleAsync()).MfaEnabled = false;
        await db.SaveChangesAsync();
        var denied = await panel.ListAccountPeriodsAsync(operatorName, account.PublicId, 1, 20);
        var deniedPayments = await panel.ListAccountPaymentsAsync(operatorName, account.PublicId, 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(payments.Status, Is.True);
            Assert.That(payments.Value.Items, Is.Empty);
            Assert.That(nonexistentPayments.Status, Is.False);
            Assert.That(deniedPayments.Status, Is.False);
            Assert.That(audit.Records.Count(x => x.Action == "platform.accounts.payments.list"), Is.EqualTo(2));
            Assert.That(first.Status, Is.True);
            Assert.That(first.Value.Items.Single().PlanCode, Is.EqualTo("PRO"));
            Assert.That(second.Value.Items.Single().PlanCode, Is.EqualTo("BASIC"));
            Assert.That(nonexistent.Status, Is.False);
            Assert.That(invalid.Status, Is.False);
            Assert.That(denied.Status, Is.False);
            Assert.That(audit.Records.Count(x => x.Action == "platform.accounts.periods.list"), Is.EqualTo(3));
        }
    }

    /// <summary>La inicialización es única y la asignación exige otro usuario con MFA.</summary>
    [Test]
    public async Task Administration_of_permissions_prevents_self_assignment_and_revokes_to_instant()
    {
        await using var db = CreateContext();
        var admin = PrepareData(db);
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        await db.SaveChangesAsync();
        (await db.Users.SingleAsync(x => x.Id == 1)).MfaEnabled = true;
        await db.SaveChangesAsync();
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
        var repo = new PlatformPermissionRepository(db);
        var service = new PlatformPermissionService(repo, TimeProvider.System);

        var initial = await service.InitializeAsync(admin, "TICKET-1", "operations");
        var repeated = await service.InitializeAsync(operatorName, "TICKET-2", "operations");
        var auto = await service.ChangeAsync(admin, admin, new PlatformPermissionRequest(PlatformPermissions.PaymentsResolve, true, null, "No permitido"));
        var granted = await service.ChangeAsync(admin, operatorName, new PlatformPermissionRequest(PlatformPermissions.PaymentsQuery, true, null, "Atención de pagos"));
        var before = await repo.ListCurrentAsync(operatorName, DateTime.UtcNow);
        var revoked = await service.ChangeAsync(admin, operatorName, new PlatformPermissionRequest(PlatformPermissions.PaymentsQuery, false, null, "Fin de funciones"));
        var after = await repo.ListCurrentAsync(operatorName, DateTime.UtcNow);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(initial.Status, Is.True);
            Assert.That(repeated.Status, Is.False);
            Assert.That(auto.Status, Is.False);
            Assert.That(granted.Status, Is.True);
            Assert.That(before, Contains.Item(PlatformPermissions.PaymentsQuery));
            Assert.That(revoked.Status, Is.True);
            Assert.That(after, Is.Empty);
            Assert.That(await db.Audits.CountAsync(x => x.Action.StartsWith("platform.permissions.")), Is.EqualTo(3));
        }
    }

    /// <summary>La asignación no utiliza una hora obsoleta para aceptar permisos vencidos.</summary>
    [Test]
    public async Task Administration_of_permissions_rejects_validity_expired_to_save()
    {
        await using var db = CreateContext();
        var actor = PrepareData(db);
        await db.SaveChangesAsync();
        var instant = DateTime.UtcNow;
        var user = await db.Users.SingleAsync();
        user.MfaEnabled = true;
        var recipient = new AppUser { Id = 2, Active = true, MfaEnabled = true, Email = "destinatario@example.invalid", Names = "Destino", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash" };
        db.Users.Add(recipient);
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = user.Id, Code = PlatformPermissions.PermissionsManage, ExpiresAt = instant.AddSeconds(-1) });
        await db.SaveChangesAsync();
        var repo = new PlatformPermissionRepository(db, null, new FixedClock(new DateTimeOffset(instant)));

        var authorized = await repo.ChangeAsync(actor, recipient.PublicId, PlatformPermissions.PaymentsResolve, true, null, "Prueba", instant.AddMinutes(-1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(authorized, Is.False);
            Assert.That(await db.Set<PlatformUserPermission>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.permissions.conceder"), Is.Zero);
        }
    }

    /// <summary>Los permisos de plataforma requieren persona activa, MFA y asignación vigente.</summary>
    [Test]
    public async Task Permissions_of_platform_require_user_active_mfa_and_validity()
    {
        await using var db = CreateContext();
        var id = PrepareData(db);
        await db.SaveChangesAsync();
        var user = await db.Users.SingleAsync();
        var now = DateTime.UtcNow;
        db.Set<PlatformUserPermission>().AddRange(
            new PlatformUserPermission { UserId = user.Id, Code = PlatformPermissions.PaymentsQuery, ExpiresAt = now.AddMinutes(1) },
            new PlatformUserPermission { UserId = user.Id, Code = PlatformPermissions.PaymentsResolve, ExpiresAt = now });
        await db.SaveChangesAsync();
        var repository = new PlatformPermissionRepository(db);

        var withoutMfa = await repository.ListCurrentAsync(id, now);
        user.MfaEnabled = true;
        await db.SaveChangesAsync();
        var current = await repository.ListCurrentAsync(id, now);
        user.Active = false;
        await db.SaveChangesAsync();
        var inactive = await repository.ListCurrentAsync(id, now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutMfa, Is.Empty);
            Assert.That(current, Is.EqualTo([PlatformPermissions.PaymentsQuery]));
            Assert.That(inactive, Is.Empty);
        }
    }

    /// <summary>El panel lista intentos pendientes solo para operadores con MFA y registra la consulta.</summary>
    [Test]
    public async Task Panel_list_attempt_ambiguous_without_expose_reference()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        Assert.That((await CreateCheckout(db, new FakeGateway { Failure = true }).PrepareAsync(1, owner, order.Value.PublicId, Confirm(order.Value))).Status, Is.True);
        var audit = new FakeAudit();
        var panel = new PlatformPanelService(new PlatformPanelRepository(db), new UserRepository(db), audit, TimeProvider.System, new PaymentApplicationRepository(db));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await panel.ListPendingAttemptsAsync(owner, 1, 20)).Status, Is.False);
            Assert.That((await panel.ListPendingCardsAsync(owner, 1, 20)).Status, Is.False);
        }
        db.Set<PaymentCard>().Add(new PaymentCard { AccountId = 1, Status = PaymentCardStatus.UnknownResult, IdempotencyKey = Guid.NewGuid(), TermsVersion = "prueba" });
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();

        var list = await panel.ListPendingAttemptsAsync(owner, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Status, Is.True);
            Assert.That(list.Value.Total, Is.EqualTo(1));
            Assert.That(list.Value.Items.Single().OrderId, Is.EqualTo(order.Value.PublicId));
            Assert.That(list.Value.Items.Single().Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
            Assert.That(list.Value.Items.Single().HasReference, Is.False);
            Assert.That(audit.Records.Count(x => x.Action == "platform.payments.attempts.list"), Is.EqualTo(1));
            Assert.That((await panel.ListPendingAttemptsAsync(owner, 0, 20)).Status, Is.False);
        }
        var cards = await panel.ListPendingCardsAsync(owner, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cards.Status, Is.True);
            Assert.That(cards.Value.Total, Is.EqualTo(1));
            Assert.That(audit.Records.Count(x => x.Action == "platform.cards.pendingItems.list"), Is.EqualTo(1));
            Assert.That((await panel.ListPendingCardsAsync(owner, 0, 20)).Status, Is.False);
        }
    }
}