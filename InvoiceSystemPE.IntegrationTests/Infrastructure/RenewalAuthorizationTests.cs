using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Comprueba las condiciones y revocación de renovación sin efectuar cargos.</summary>
[TestFixture]
public sealed class RenewalAuthorizationTests
{
    /// <summary>La renovación negociada conserva el precio y los beneficios después del pago confirmado.</summary>
    [Test]
    public async Task Reservation_custom_keeps_price_and_benefits_negotiated()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var now = DateTime.UtcNow;
        var account = new Account { Id = 1, Active = true };
        var user = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Email = "titular@example.invalid", Active = true };
        var plan = new SubscriptionPlan { Id = 1, Code = "BASIC", Name = "Básico", MonthlyPrice = 39, Active = true, MaxCompanies = 1 };
        var request = new CustomPlanRequest { Account = account, RequestedBy = user.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 5, Users = 3, MonthlyDocuments = 1000 };
        var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 100, RenewalPrice = 140, Currency = "PEN", Cycle = BillingCycle.Monthly, MaxCompanies = 5, MaxUsers = 3, MaxDocuments = 1000, AllowsApi = true, AcceptedBy = user.PublicId, AcceptedAt = now.AddDays(-1) };
        var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
        var period = new SubscriptionPeriod { Account = account, Subscription = subscription, CustomProposal = proposal, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly, Amount = 100, Currency = "PEN", MaxCompanies = 5, MaxUsers = 3, MaxMonthlyDocuments = 1000, AllowsApi = true, Start = subscription.StartDate, End = subscription.EndDate.Value };
        var card = new PaymentCard { Account = account, Status = PaymentCardStatus.Active, IdempotencyKey = Guid.NewGuid() };
        var protector = new CardReferenceProtector(new EphemeralDataProtectionProvider());
        card.ProtectedCard = protector.Protect(1, card.PublicId, false, "crd_test_ficticia");
        db.AddRange(period, card, user, new Company { Id = 10, Account = account }, new AccountUser { Account = account, User = user, IsOwner = true });
        await db.SaveChangesAsync();
        var settings = new PaymentCardOptions { RenewalTermsVersion = "v1", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de prueba" };
        var service = new RenewalAuthorizationService(new CompanyRepository(db), new SecurityRepository(db), new RenewalAuthorizationRepository(db), settings, TimeProvider.System);
        var renewalRequest = new RenewalAuthorizationRequest(card.PublicId, "BASIC", BillingCycle.Monthly, 140, "PEN", "v1", true, settings.RenewalConditionFingerprint());
        var authorization = await service.AuthorizeAsync(10, user.PublicId, renewalRequest);
        Assert.That(authorization.Status, Is.True, authorization.Message);
        var repository = new RenewalReservationRepository(db, settings);
        var reservation = await repository.ReserveAsync(authorization.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30));
        Assert.That(reservation, Is.Not.Null);
        Assert.That(reservation.PeriodPrice, Is.EqualTo(140));
        proposal.RenewalPrice = 141;
        await db.SaveChangesAsync();
        Assert.That((await repository.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow)).Attempt, Is.Null);
        proposal.RenewalPrice = 140;
        await db.SaveChangesAsync();
        var (Attempt, Created) = await repository.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Created, Is.True);
            Assert.That(Attempt.Order.Amount, Is.EqualTo(140));
            Assert.That(Attempt.Order.MaxCompanies, Is.EqualTo(5));
            Assert.That(Attempt.Order.AllowsApi, Is.True);
        }
        proposal.RenewalPrice = 141;
        await db.SaveChangesAsync();
        Assert.That(await repository.TakeForSubmissionAsync(reservation.PublicId, "v1", DateTime.UtcNow), Is.Null);
        proposal.RenewalPrice = 140;
        await db.SaveChangesAsync();
        var reservedOrder = await db.Set<SubscriptionOrder>().SingleAsync(x => x.Id == Attempt.Order.Id);
        reservedOrder.MaxCompanies = 6;
        await db.SaveChangesAsync();
        Assert.That(await repository.TakeForSubmissionAsync(reservation.PublicId, "v1", DateTime.UtcNow), Is.Null);
        reservedOrder.MaxCompanies = 5;
        await db.SaveChangesAsync();
        var charge = new GatewayCharge("chr_test_ficticio", 14000, 14000, "PEN", Attempt.Order.PublicId, true, true, false, 0);
        var gateway = new SimulatedChargeGateway { Charge = charge };
        var processor = new TokenizedChargesService(null, null, null, new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), null, null, null, gateway, null, TimeProvider.System);
        var issuer = new RenewalSubmissionService(repository, new PaymentAttemptRepository(db), protector, gateway, processor, settings, TimeProvider.System);
        var result = await issuer.SendAsync(reservation.PublicId);
        Assert.That(result.Status, Is.True, result.Message);
        var renewed = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.Id != period.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True, result.Message);
            Assert.That(gateway.Sent, Is.EqualTo(1));
            Assert.That(renewed.CustomProposalId, Is.EqualTo(proposal.Id));
            Assert.That(renewed.Amount, Is.EqualTo(140));
            Assert.That(renewed.MaxCompanies, Is.EqualTo(5));
            Assert.That(renewed.AllowsApi, Is.True);
            Assert.That((await db.Set<RenewalAuthorization>().SingleAsync()).SubscriptionPeriodId, Is.EqualTo(renewed.Id));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await issuer.SendAsync(reservation.PublicId)).Status, Is.False);
            Assert.That(gateway.Sent, Is.EqualTo(1));
        }
    }

    /// <summary>Solo se guardan condiciones correctas y se conserva la revocación auditada.</summary>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task Authorization_requires_holder_card_period_and_price_current(bool submissionFailure, bool revokeDuringSubmission)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var currentCompany = new CurrentCompany();
        currentCompany.Set(10);
        await using var db = new AppDbContext(options, currentCompany);
        var now = DateTime.UtcNow;
        var account = new Account { Id = 1, Active = true };
        var user = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Email = "titular@example.invalid", Active = true };
        var plan = new SubscriptionPlan { Id = 1, Code = "BASIC", MonthlyPrice = 39, Active = true };
        var subscription = new Subscription { Id = 1, Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
        var period = new SubscriptionPeriod { Account = account, Subscription = subscription, PlanCode = "BASIC", Cycle = BillingCycle.Monthly, Amount = 39, CycleReferencePrice = 39, Currency = "PEN", Start = now.AddDays(-1), End = now.AddDays(29) };
        var card = new PaymentCard { Account = account, Status = PaymentCardStatus.Active, IdempotencyKey = Guid.NewGuid() };
        var protector = new CardReferenceProtector(new EphemeralDataProtectionProvider());
        card.ProtectedCard = protector.Protect(1, card.PublicId, false, "crd_test_ficticia");
        db.AddRange(account, user, plan, subscription, period, card, new Company { Id = 10, Account = account }, new AccountUser { Account = account, User = user, IsOwner = true });
        await db.SaveChangesAsync();
        var settings = new PaymentCardOptions { RenewalTermsVersion = "v1", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de prueba" };
        var service = new RenewalAuthorizationService(new CompanyRepository(db), new SecurityRepository(db), new RenewalAuthorizationRepository(db), settings, TimeProvider.System);
        var request = new RenewalAuthorizationRequest(card.PublicId, "BASIC", BillingCycle.Monthly, 39, "PEN", "v1", true, settings.RenewalConditionFingerprint());

        Assert.That((await service.TermsAsync(10, user.PublicId)).Value.Version, Is.EqualTo("v1"));
        settings.RenewalTermsUrl = "http://ejemplo.invalid/terms";
        Assert.That((await service.AuthorizeAsync(10, user.PublicId, request)).Status, Is.False);
        settings.RenewalTermsUrl = "https://ejemplo.invalid/terms";
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.AuthorizeAsync(10, Guid.NewGuid(), request)).Status, Is.False);
            Assert.That((await service.AuthorizeAsync(10, user.PublicId, request with { MaxAmount = 38 })).Status, Is.False);
            Assert.That((await service.AuthorizeAsync(10, user.PublicId, request with { AcceptsTerms = false })).Status, Is.False);
        }
        settings.RenewalTermsText = "Condiciones modificadas";
        Assert.That((await service.AuthorizeAsync(10, user.PublicId, request)).Status, Is.False);
        settings.RenewalTermsText = "Condiciones de prueba";
        period.CustomProposalId = 999;
        await db.SaveChangesAsync();
        Assert.That((await service.AuthorizeAsync(10, user.PublicId, request)).Status, Is.False);
        period.CustomProposalId = null;
        await db.SaveChangesAsync();
        var authorized = await service.AuthorizeAsync(10, user.PublicId, request);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(authorized.Status, Is.True);
            Assert.That(authorized.Value.AvailableAutomaticCharge, Is.False);
            Assert.That(authorized.Value.TermsText, Is.EqualTo(settings.RenewalTermsText));
            Assert.That(authorized.Value.ConditionFingerprint, Is.EqualTo(settings.RenewalConditionFingerprint()));
            Assert.That(authorized.Value.TermsUrl, Is.EqualTo(settings.RenewalTermsUrl));
        }
        var evidence = await db.Set<RenewalAuthorization>().SingleAsync();
        var originalText = evidence.TermsTextUtf8;
        evidence.TermsTextUtf8 = System.Text.Encoding.UTF8.GetBytes("Texto alterado");
        await db.SaveChangesAsync();
        Assert.That((await service.GetAsync(10, user.PublicId)).Status, Is.False);
        evidence.TermsTextUtf8 = originalText;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.GetAsync(10, user.PublicId)).Value.TermsText, Is.EqualTo("Condiciones de prueba"));
            Assert.That((await service.GetAsync(10, Guid.NewGuid())).Status, Is.False);
        }
        var companies = new CompanyRepository(db);
        var security = new SecurityRepository(db);
        var subscriptions = new SubscriptionRepository(db);
        var coupons = new CouponRepository(db);
        var projection = new RenewalProjectionService(companies, security, subscriptions, new RenewalAuthorizationRepository(db), new ChangeQuoteService(companies, security, subscriptions, TimeProvider.System, coupons), coupons, settings);
        var current = await projection.QueryAsync(10, user.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(current.Status, Is.True);
            Assert.That(current.Value.ReferentialAmount, Is.EqualTo(39));
            Assert.That(current.Value.LimitInside, Is.True);
            Assert.That(current.Value.AvailableAutomaticCharge, Is.False);
        }
        plan.MonthlyPrice = 45;
        await db.SaveChangesAsync();
        var uploaded = await projection.QueryAsync(10, user.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(uploaded.Value.ReferentialAmount, Is.EqualTo(45));
            Assert.That(uploaded.Value.LimitInside, Is.False);
        }
        var reservations = new RenewalReservationRepository(db, settings);
        period.CustomProposalId = 999;
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await projection.QueryAsync(10, user.PublicId)).Status, Is.False);
            Assert.That(await reservations.ReserveAsync(authorized.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        }
        period.CustomProposalId = null;
        await db.SaveChangesAsync();
        settings.RenewalTermsText = "Condiciones modificadas";
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await projection.QueryAsync(10, user.PublicId)).Status, Is.False);
            Assert.That(await reservations.ReserveAsync(authorized.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        }
        settings.RenewalTermsText = "Condiciones de prueba";
        Assert.That(await reservations.ReserveAsync(authorized.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        plan.MonthlyPrice = 39;
        await db.SaveChangesAsync();
        Assert.That(await reservations.ReserveAsync(authorized.Value.Id, "otra", DateTime.UtcNow, TimeSpan.FromDays(30)), Is.Null);
        var reservation = await reservations.ReserveAsync(authorized.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reservation.Amount, Is.EqualTo(39));
            Assert.That((await reservations.ReserveAsync(authorized.Value.Id, "v1", DateTime.UtcNow, TimeSpan.FromDays(30))).Id, Is.EqualTo(reservation.Id));
        }
        plan.MonthlyPrice = 45;
        await db.SaveChangesAsync();
        Assert.That((await reservations.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow)).Attempt, Is.Null);
        plan.MonthlyPrice = 39;
        await db.SaveChangesAsync();
        settings.RenewalTermsText = "Condiciones modificadas";
        Assert.That((await reservations.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow)).Attempt, Is.Null);
        settings.RenewalTermsText = "Condiciones de prueba";
        var (attempt, created) = await reservations.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow);
        var (attemptRepeated, createdRepeated) = await reservations.PrepareAttemptAsync(reservation.PublicId, "v1", DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(created, Is.True);
            Assert.That(createdRepeated, Is.False);
            Assert.That(attemptRepeated.Id, Is.EqualTo(attempt.Id));
            Assert.That(attempt.Method, Is.EqualTo(PaymentAttemptMethod.RecurringCharge));
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.EqualTo(1));
        }
        var authorizationRecord = await db.Set<RenewalAuthorization>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(System.Text.Encoding.UTF8.GetString(authorizationRecord.TermsTextUtf8), Is.EqualTo(settings.RenewalTermsText));
            Assert.That(authorizationRecord.ConditionFingerprint, Is.EqualTo(settings.RenewalConditionFingerprint()));
        }
        settings.RenewalTermsText = "Condiciones modificadas";
        Assert.That(await reservations.TakeForSubmissionAsync(reservation.PublicId, "v1", DateTime.UtcNow), Is.Null);
        settings.RenewalTermsText = "Condiciones de prueba";
        authorizationRecord.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        Assert.That(await reservations.TakeForSubmissionAsync(reservation.PublicId, "v1", DateTime.UtcNow), Is.Null);
        authorizationRecord.RevokedAt = null;
        await db.SaveChangesAsync();
        var charge = new GatewayCharge("chr_test_ficticio", 3900, 3900, "PEN", attempt.Order.PublicId, true, true, false, 0);
        var gateway = new SimulatedChargeGateway { Charge = charge, FailSubmission = submissionFailure };
        if (revokeDuringSubmission)
        {
            gateway.BeforeRespond = async () =>
            {
                var revocation = await service.RevokeAsync(10, user.PublicId);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(revocation.Status, Is.True);
                    Assert.That(revocation.Value.PendingCharge, Is.True);
                }
            };
        }
        var processor = new TokenizedChargesService(null, null, null, new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), null, null, null, gateway, null, TimeProvider.System);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await processor.ProcessQueriedChargeAsync(charge with { Cents = 3800 })).Status, Is.False);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
        var issuer = new RenewalSubmissionService(reservations, new PaymentAttemptRepository(db), protector, gateway, processor, settings, TimeProvider.System);
        var processOptions = new AutomaticRenewalOptions { Enabled = false, AdvanceHours = 720, BatchSize = 10 };
        var process = new RenewalProcessorService(reservations, issuer, gateway, settings, processOptions, TimeProvider.System);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await process.ProcessBatchAsync(0)).Evaluated, Is.Zero);
            Assert.That(gateway.Sent, Is.Zero);
        }
        processOptions.Enabled = true;
        var submissionResult = await process.ProcessBatchAsync(0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(submissionResult.Evaluated, Is.EqualTo(1));
            Assert.That(submissionResult.Verified, Is.EqualTo(submissionFailure ? 0 : 1));
            Assert.That(submissionResult.Pending, Is.EqualTo(submissionFailure ? 1 : 0));
            Assert.That(gateway.Sent, Is.EqualTo(1));
            Assert.That((await process.ProcessBatchAsync(0)).Evaluated, Is.Zero);
        }
        Assert.That(gateway.Sent, Is.EqualTo(1));
        if (submissionFailure)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<PaymentAttempt>().SingleAsync()).Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            }
        }
        else
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await processor.ProcessQueriedChargeAsync(charge)).Status, Is.True);
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.EqualTo(2));
            }
            var renewedPeriod = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.Id != period.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<RenewalAuthorization>().AsNoTracking().SingleAsync()).SubscriptionPeriodId, Is.EqualTo(revokeDuringSubmission ? period.Id : renewedPeriod.Id));
                Assert.That(reservation.SourcePeriodId, Is.EqualTo(period.Id));
            }
        }

        if (revokeDuringSubmission)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await service.GetAsync(10, user.PublicId)).Value, Is.Null);
                Assert.That((await db.Set<RenewalAuthorization>().AsNoTracking().SingleAsync()).RevokedAt, Is.Not.Null);
            }
            return;
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.AuthorizeAsync(10, user.PublicId, request)).Status, Is.False);
            Assert.That((await service.GetAsync(10, user.PublicId)).Value.Id, Is.EqualTo(authorized.Value.Id));
        }
        var cardRepository = new PaymentCardRepository(db);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await cardRepository.DisableAsync(account.Id, card.PublicId, now), Is.False);
            var revoked = await service.RevokeAsync(10, user.PublicId);
            Assert.That(revoked.Status, Is.True);
            Assert.That(revoked.Value.PendingCharge, Is.EqualTo(submissionFailure));
            Assert.That(await reservations.ReserveAsync(authorized.Value.Id, "v1", now, TimeSpan.FromDays(30)), Is.Null);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await cardRepository.DisableAsync(account.Id, card.PublicId, now), Is.True);
            Assert.That((await service.GetAsync(10, user.PublicId)).Value, Is.Null);
            Assert.That((await db.Set<RenewalAuthorization>().SingleAsync()).RevokedBy, Is.EqualTo(user.PublicId));
            Assert.That(db.Audits.Select(x => x.Action), Does.Contain("subscription.renewal.authorize").And.Contain("subscription.renewal.revoke"));
        }
    }

    private sealed class SimulatedChargeGateway : IChargeGateway, IRecurringChargeGateway
    {
        public GatewayCharge Charge { get; set; }
        public int Sent { get; private set; }
        public bool FailSubmission { get; set; }
        public Func<Task> BeforeRespond { get; set; }

        public bool Available()
        {
            return true;
        }

#pragma warning disable S4136
        public Task<GatewayCharge> CreateAsync(GatewayChargeRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S4136
        {
            throw new NotSupportedException();
        }

        public Task<GatewayCharge> QueryAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Charge);
        }

        public async Task<GatewayCharge> CreateAsync(GatewayRecurringChargeRequest request, CancellationToken cancellationToken = default)
        {
            Assert.That(request.Card, Is.EqualTo("crd_test_ficticia"));
            Sent++;
            if (BeforeRespond is not null)
            {
                await BeforeRespond();
            }

            if (FailSubmission)
            {
                throw new HttpRequestException();
            }

            return Charge;
        }
    }
}