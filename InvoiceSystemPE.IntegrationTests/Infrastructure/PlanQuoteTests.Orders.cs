using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Cotizaciones y órdenes de contratación.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>El dueño consulta el precio elegido sin modificar su período de prueba.</summary>
    [TestCase(BillingCycle.Monthly, 39)]
    [TestCase(BillingCycle.Annual, 390)]
    public async Task Owner_query_price_without_activate_plan(BillingCycle cycle, decimal price)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();

        var result = await CreateService(db).QueryAsync(1, owner, new PlanQuoteRequest("BASIC", cycle));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.ReferentialAmount, Is.EqualTo(price));
            Assert.That(result.Value.IsReferential, Is.True);
            Assert.That((await db.Subscriptions.SingleAsync()).Status, Is.EqualTo(SubscriptionStatus.Test));
            Assert.That((await db.Subscriptions.SingleAsync()).Plan.Code, Is.EqualTo("TRIAL"));
        }
    }

    /// <summary>Una persona ajena a la cuenta no puede consultar la contratación.</summary>
    [Test]
    public async Task User_foreign_not_can_quote()
    {
        await using var db = CreateContext();
        PrepareData(db);
        await db.SaveChangesAsync();

        var result = await CreateService(db).QueryAsync(1, Guid.NewGuid(), new PlanQuoteRequest("BASIC", BillingCycle.Monthly));

        Assert.That(result.Status, Is.False);
    }

    /// <summary>No se calcula un cambio de un plan pagado sin información histórica para prorratear.</summary>
    [Test]
    public async Task Change_of_plan_paid_not_invents_proration()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        (await db.Subscriptions.SingleAsync()).Status = SubscriptionStatus.Active;
        await db.SaveChangesAsync();

        var result = await CreateService(db).QueryAsync(1, owner, new PlanQuoteRequest("BASIC", BillingCycle.Monthly));

        Assert.That(result.Status, Is.False);
    }

    /// <summary>Un reintento conserva la misma orden y una clave reutilizada con otros datos se rechaza.</summary>
    [Test]
    public async Task Request_is_idempotent_and_not_active_the_plan()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var idempotencyKey = Guid.NewGuid();
        var request = new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, idempotencyKey);

        var first = await service.CreateAsync(1, owner, request);
        var repeated = await service.CreateAsync(1, owner, request);
        var different = await service.CreateAsync(1, owner, request with { Cycle = BillingCycle.Annual, ExpectedAmount = 390 });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Value.PublicId, Is.EqualTo(first.Value.PublicId));
            Assert.That(different.Status, Is.False);
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.EqualTo(1));
            Assert.That((await db.Subscriptions.SingleAsync()).Status, Is.EqualTo(SubscriptionStatus.Test));
        }
    }

    /// <summary>Si cambia el precio se exige volver a consultar antes de registrar una orden.</summary>
    [Test]
    public async Task Price_outdated_not_generates_order()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();

        var result = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 35, Guid.NewGuid()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Un usuario ajeno no puede crear una orden aunque conozca la clave de un intento.</summary>
    [Test]
    public async Task Request_foreign_not_accesses_order_existing()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var request = new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid());
        var first = await service.CreateAsync(1, owner, request);

        var foreign = await service.CreateAsync(1, Guid.NewGuid(), request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(foreign.Status, Is.False);
        }
    }

    /// <summary>Un cambio sin importe no crea un pago y solo se aplica una vez.</summary>
    [Test]
    public async Task Change_without_charge_requires_acceptance_and_is_idempotent()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = DateTime.UtcNow.AddDays(-30);
        var end = DateTime.UtcNow.AddSeconds(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        (await db.Plans.SingleAsync(x => x.Code == "BASIC")).MonthlyPrice = 60;
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var order = await service.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Monthly, false, 0, Guid.NewGuid()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(order.Status, Is.True);
            Assert.That((await service.ApplyChangeWithoutChargeAsync(1, owner, order.Value.PublicId)).Status, Is.False);
            Assert.That((await service.AcceptChangeAsync(1, owner, order.Value.PublicId, new ChangeAcceptanceRequest(true, order.Value))).Status, Is.True);
        }

        var first = await service.ApplyChangeWithoutChargeAsync(1, owner, order.Value.PublicId);
        var repeated = await service.ApplyChangeWithoutChargeAsync(1, owner, order.Value.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Status, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.ChangeOrderWithoutChargeId != null), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.change.without-charge"), Is.EqualTo(1));
        }
        var history = await service.ListAsync(1, owner, 1, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Value.Items.Single().Start, Is.EqualTo(order.Value.ProposedStart));
            Assert.That(history.Value.Items.Single().VerifiedPayment, Is.False);
        }
    }

    /// <summary>La orden de cambio conserva la cotización y no altera ni cobra la suscripción.</summary>
    [Test]
    public async Task Order_of_change_is_idempotent_and_not_active_the_plan()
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
        var request = new ChangeOrderRequest("BASIC", BillingCycle.Annual, true, 390, Guid.NewGuid());

        var first = await service.CreateChangeAsync(1, owner, request);
        var repeated = await service.CreateChangeAsync(1, owner, request);
        var different = await service.CreateChangeAsync(1, owner, request with { OnFinish = false });
        var foreign = await service.CreateChangeAsync(1, Guid.NewGuid(), request with { IdempotencyKey = Guid.NewGuid() });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(repeated.Value.PublicId, Is.EqualTo(first.Value.PublicId));
            Assert.That(first.Value.ProposedStart, Is.EqualTo(end));
            Assert.That(first.Value.QuoteExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.QuoteExpiresAt, Is.LessThanOrEqualTo(end));
            Assert.That(different.Status, Is.False);
            Assert.That(foreign.Status, Is.False);
            Assert.That((await db.Set<SubscriptionOrder>().SingleAsync()).SourcePeriodId, Is.EqualTo(current.SubscriptionPeriod.Id));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(1));
        }

        var withoutAccept = await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, first.Value.PublicId, Confirm(first.Value));
        Assert.That(withoutAccept.Status, Is.False);
        var altered = await service.AcceptChangeAsync(1, owner, first.Value.PublicId, new ChangeAcceptanceRequest(true, first.Value with { Amount = 1 }));
        var acceptanceForeign = await service.AcceptChangeAsync(1, Guid.NewGuid(), first.Value.PublicId, new ChangeAcceptanceRequest(true, first.Value));
        var accepted = await service.AcceptChangeAsync(1, owner, first.Value.PublicId, new ChangeAcceptanceRequest(true, first.Value));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(altered.Status, Is.False);
            Assert.That(acceptanceForeign.Status, Is.False);
            Assert.That(accepted.Status, Is.True);
            Assert.That((await db.Set<SubscriptionOrder>().SingleAsync()).ChangeAcceptedBy, Is.EqualTo(owner));
        }

        var checkout = await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, first.Value.PublicId, Confirm(first.Value));
        var charge = await CreateCharges(db, new FakeChargeGateway()).CreateAsync(1, owner, first.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = Confirm(first.Value).Terms });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(checkout.Status, Is.True);
            Assert.That(charge.Status, Is.False);
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.EqualTo(1));
        }

        var nearEnd = DateTime.UtcNow.AddMinutes(2);
        current.EndDate = nearEnd;
        current.SubscriptionPeriod.End = nearEnd;
        await db.SaveChangesAsync();
        var near = await service.CreateChangeAsync(1, owner, request with { IdempotencyKey = Guid.NewGuid() });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(near.Status, Is.True);
            Assert.That(near.Value.QuoteExpiresAt, Is.EqualTo(nearEnd));
        }
        var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
        plan.AnnualPrice++;
        await db.SaveChangesAsync();
        var changedPrice = await service.AcceptChangeAsync(1, owner, near.Value.PublicId, new ChangeAcceptanceRequest(true, near.Value));
        Assert.That(changedPrice.Status, Is.False);
        plan.AnnualPrice--;
        var expiration = DateTime.UtcNow.AddMinutes(-1);
        (await db.Set<SubscriptionOrder>().SingleAsync(x => x.PublicId == near.Value.PublicId)).QuoteExpiresAt = expiration;
        await db.SaveChangesAsync();
        var expired = await service.AcceptChangeAsync(1, owner, near.Value.PublicId, new ChangeAcceptanceRequest(true, near.Value with { QuoteExpiresAt = expiration }));
        Assert.That(expired.Status, Is.False);
    }

    /// <summary>Un período promocional gratuito se puede renovar sin generar crédito ficticio.</summary>
    [Test]
    public async Task Period_free_allows_quote_renewal_and_improvement_without_credit()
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
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "PROMO", PlanName = "Promocional", Cycle = BillingCycle.Monthly, Amount = 0, ValueForCredit = 0, CycleReferencePrice = 30, Currency = "PEN", Start = start, End = end };
        await db.SaveChangesAsync();
        var service = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), new FixedClock(new DateTimeOffset(start.AddDays(15))), new CouponRepository(db));

        var renewal = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, true));
        var improvement = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewal.Status, Is.True);
            Assert.That(renewal.Value.ReferentialAmount, Is.EqualTo(39));
            Assert.That(improvement.Status, Is.True);
            Assert.That(improvement.Value.ConsumedNotCredit, Is.Zero);
            Assert.That(improvement.Value.ReferentialAmount, Is.EqualTo(19.50m));
        }
    }

    /// <summary>Una mejora posterior conserva el valor proveniente del crédito y del abono anterior.</summary>
    [Test]
    public async Task Improvement_successive_uses_value_creditable_and_price_of_cycle()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddDays(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 12.5m, ValueForCredit = 30m, CycleReferencePrice = 60m, Currency = "PEN", Start = start, End = end };
        var destination = await db.Plans.SingleAsync(x => x.Code == "BASIC");
        destination.MonthlyPrice = 90;
        await db.SaveChangesAsync();
        var service = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), new FixedClock(new DateTimeOffset(start.AddDays(15))), new CouponRepository(db));

        var quote = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(quote.Status, Is.True);
            Assert.That(quote.Value.ConsumedNotCredit, Is.EqualTo(15m));
            Assert.That(quote.Value.ProportionalCost, Is.EqualTo(45m));
            Assert.That(quote.Value.ReferentialAmount, Is.EqualTo(30m));
        }

        current.SubscriptionPeriod.ValueForCredit = 100m;
        await db.SaveChangesAsync();
        var surplus = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(surplus.Status, Is.False);
            Assert.That(surplus.Message, Does.Contain("crédito"));
        }

        destination.MonthlyPrice = 50;
        await db.SaveChangesAsync();
        Assert.That((await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false))).Status, Is.False);
    }

    /// <summary>La simulación diferencia una mejora proporcional de un cambio al final sin alterar el plan.</summary>
    [Test]
    public async Task Simulates_change_of_plan_without_create_one_order()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddDays(30);
        var current = await db.Subscriptions.SingleAsync();
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        (await db.Plans.SingleAsync(x => x.Code == "BASIC")).MonthlyPrice = 60;
        await db.SaveChangesAsync();
        var service = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), new FixedClock(new DateTimeOffset(start.AddDays(15))), new CouponRepository(db));

        var immediate = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        var alFinal = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Annual, true));
        var cycleChange = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Annual, false));
        var foreign = await service.QueryAsync(1, Guid.NewGuid(), new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));

        var destinationPlan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
        destinationPlan.MaxCompanies = 5;
        await db.SaveChangesAsync();
        var unlimitedReduce = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        current.SubscriptionPeriod.MaxCompanies = 3;
        current.SubscriptionPeriod.AllowsApi = true;
        await db.SaveChangesAsync();
        var losesApi = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, false));
        var scheduledReduction = await service.QueryAsync(1, owner, new ChangeQuoteRequest("BASIC", BillingCycle.Monthly, true));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(immediate.Status, Is.True);
            Assert.That(immediate.Value.ConsumedNotCredit, Is.EqualTo(17.50m));
            Assert.That(immediate.Value.ProportionalCost, Is.EqualTo(30m));
            Assert.That(immediate.Value.ReferentialAmount, Is.EqualTo(12.50m));
            Assert.That(immediate.Value.ProposedEnd, Is.EqualTo(end));
            Assert.That(alFinal.Value.ProposedStart, Is.EqualTo(end));
            Assert.That(alFinal.Value.ReferentialAmount, Is.EqualTo(390m));
            Assert.That(cycleChange.Status, Is.False);
            Assert.That(foreign.Status, Is.False);
            Assert.That(unlimitedReduce.Status, Is.False);
            Assert.That(losesApi.Status, Is.False);
            Assert.That(scheduledReduction.Status, Is.True);
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.Zero);
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(1));
        }
    }
}