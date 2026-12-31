using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica aislamiento, idempotencia y auditoría de solicitudes comerciales.</summary>
[TestFixture]
public sealed class CustomPlanRequestTests
{
    private static readonly Guid TestDestination = Guid.NewGuid();
    private static readonly int[] ExpectedVersions = [2, 1];

    /// <summary>El cierre y la aceptación concurrentes producen un único estado coherente.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Closing_and_acceptance_not_overlap_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta", ContactEmail = "cuenta@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Ana", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "hash", Active = true };
            var operatorName = new AppUser { Email = "operador@example.invalid", Names = "Luis", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "hash", Active = true, MfaEnabled = true };
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var request = new CustomPlanRequest { Account = account, IdempotencyKey = Guid.NewGuid(), RequestedBy = holder.PublicId, Companies = 2, Users = 2, MonthlyDocuments = 100 };
            var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 100, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Condiciones de prueba", ExpiresAt = now.AddDays(1), CreatedAt = now, CreatedBy = operatorName.PublicId, Version = 1 };
            db.AddRange(proposal, operatorName, new AccountUser { Account = account, User = holder, IsOwner = true }, new PlatformUserPermission { User = operatorName, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure });
            await db.SaveChangesAsync();
            await db.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, false));
            Assert.That(await new CustomPlanRequestRepository(db).CloseAsync(request.PublicId, operatorName.PublicId, "Solicitud atendida", now), Is.False);
            var withoutPermission = new CustomPlanProposal { BasePlanId = plan.Id, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 120, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Prueba", ExpiresAt = now.AddDays(1), CreatedAt = now, CreatedBy = operatorName.PublicId };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new CustomPlanRequestRepository(db).ProposeAsync(request.PublicId, withoutPermission), Is.Null);
                Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.custom-plan.close"), Is.Zero);
            }
            await db.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, true));
            await using var aContext = new AppDbContext(options, new CurrentCompany());
            await using var bContext = new AppDbContext(options, new CurrentCompany());
            var close = new CustomPlanRequestRepository(aContext).CloseAsync(request.PublicId, operatorName.PublicId, "Solicitud atendida", now);
            var accept = new CustomPlanRequestRepository(bContext).AcceptProposalAsync(account.Id, proposal.PublicId, holder.PublicId, now);
            await Task.WhenAll((Task)close, accept).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await close) ^ ((await accept) is not null), Is.True);
            var status = await db.Set<CustomPlanRequest>().AsNoTracking().Include(x => x.Proposals).SingleAsync(x => x.Id == request.Id);
            Assert.That(status.ClosedAt is not null && status.Proposals.Any(x => x.AcceptedAt is not null), Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>El cierre administrativo conserva el motivo y no afecta propuestas aceptadas.</summary>
    [Test]
    public async Task Platform_closes_only_requests_without_acceptance()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var account = new Account { Id = 1, Active = true };
        var operatorName = new AppUser { Id = 2, Active = true, MfaEnabled = true };
        var holder = new AppUser { Id = 3, Active = true };
        var pending = new CustomPlanRequest { Account = account, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 1, MonthlyDocuments = 100 };
        var accepted = new CustomPlanRequest { Account = account, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 1, MonthlyDocuments = 100 };
        var proposal = new CustomPlanProposal { Request = accepted, AcceptedAt = DateTime.UtcNow, AcceptedBy = Guid.NewGuid() };
        var pendingProposal = new CustomPlanProposal { Request = pending, ExpiresAt = DateTime.UtcNow.AddDays(1) };
        db.AddRange(account, operatorName, holder, pendingProposal, proposal, new AccountUser { Account = account, User = holder, IsOwner = true }, new PlatformUserPermission { User = operatorName, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure });
        await db.SaveChangesAsync();
        var repo = new CustomPlanRequestRepository(db);
        var platform = new PlatformCustomPlanRequestService(repo, new UserRepository(db), new AuditLogRepository(db, new TestCustomer(), TimeProvider.System), TimeProvider.System);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await platform.CloseAsync(operatorName.PublicId, pending.PublicId, " ")).Status, Is.False);
            Assert.That((await platform.CloseAsync(operatorName.PublicId, accepted.PublicId, "Atendida")).Status, Is.False);
            Assert.That((await platform.CloseAsync(operatorName.PublicId, pending.PublicId, "  Solicitud duplicada  ")).Status, Is.True);
            Assert.That((await platform.CloseAsync(operatorName.PublicId, pending.PublicId, "Otro motivo")).Status, Is.False);
            Assert.That(pending.ClosingReason, Is.EqualTo("Solicitud duplicada"));
            Assert.That(pending.ClosedBy, Is.EqualTo(operatorName.PublicId));
            Assert.That((await platform.ListAsync(operatorName.PublicId, 0, 20)).Value.Single(x => x.Request.Id == pending.PublicId).Status, Is.EqualTo("cerrada"));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.custom-plan.close"), Is.EqualTo(1));
            Assert.That(await repo.AcceptProposalAsync(account.Id, pendingProposal.PublicId, holder.PublicId, DateTime.UtcNow), Is.Null);
        }
    }
    /// <summary>Solo el titular registra y consulta sus solicitudes; el reintento no crea cobros.</summary>
    [TestCase(0, false)]
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(0, true)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public async Task Request_is_idempotent_and_isolated_by_account(int method, bool immediateChange)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var holder = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Active = true, Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba" };
        var other = new AppUser { Id = 2, PublicId = Guid.NewGuid(), Active = true };
        db.AddRange(new PlatformUserPermission { User = holder, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure }, new SubscriptionPlan { Id = 2, Code = "BASIC", Name = "Básico", MonthlyPrice = 39, AnnualPrice = 390, Active = true }, holder, other, new Account { Id = 1, Active = true }, new Account { Id = 2, Active = true }, new Company { Id = 10, AccountId = 1 }, new Company { Id = 20, AccountId = 2 }, new AccountUser { AccountId = 1, UserId = 1, IsOwner = true }, new AccountUser { AccountId = 2, UserId = 2, IsOwner = true });
        await db.SaveChangesAsync();
        db.Set<TransferDestination>().Add(new TransferDestination { PublicId = TestDestination, FinancialInstitution = new FinancialInstitution { Code = "BANCO", Name = "Banco" }, Entity = "Banco de prueba", Holder = "Titular de prueba", Currency = "PEN", AccountNumber = "123456789" });
        await db.SaveChangesAsync();
        var service = new CustomPlanRequestService(new CompanyRepository(db), new SecurityRepository(db), new CustomPlanRequestRepository(db), TimeProvider.System);
        var input = new CustomPlanRequestInput(Guid.NewGuid(), 100, 8, 5000, true, "Estudio contable");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.RegisterAsync(10, other.PublicId, input)).Status, Is.False);
            Assert.That((await service.RegisterAsync(10, holder.PublicId, input with { Companies = 0 })).Status, Is.False);
        }
        var first = await service.RegisterAsync(10, holder.PublicId, input);
        var repeated = await service.RegisterAsync(10, holder.PublicId, input);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status && repeated.Status, Is.True);
            Assert.That(repeated.Value.Id, Is.EqualTo(first.Value.Id));
            Assert.That((await service.RegisterAsync(10, holder.PublicId, input with { Companies = 101 })).Status, Is.False);
            Assert.That((await service.ListAsync(20, other.PublicId, 0, 20)).Value, Is.Empty);
            Assert.That((await service.ListAsync(10, holder.PublicId, 0, 20)).Value, Has.Count.EqualTo(1));
            Assert.That(await db.Set<CustomPlanRequest>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.custom-plan.request"), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.Zero);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }

        var platform = new PlatformCustomPlanRequestService(new CustomPlanRequestRepository(db), new UserRepository(db), new AuditLogRepository(db, new TestCustomer(), TimeProvider.System), TimeProvider.System);
        Assert.That((await platform.ListAsync(holder.PublicId, 0, 20)).Status, Is.False);
        holder.MfaEnabled = true;
        await db.SaveChangesAsync();
        var list = await platform.ListAsync(holder.PublicId, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Status, Is.True);
            Assert.That(list.Value.Single().Request.Id, Is.EqualTo(first.Value.Id));
            Assert.That(list.Value.Single().Status, Is.EqualTo("pending"));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.custom-plans.list"), Is.EqualTo(1));
        }

        var proposals = new CustomProposalService(new CustomPlanRequestRepository(db), new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new SubscriptionRepository(db), new PaymentApplicationRepository(db), new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var proposalInput = new CustomProposalInput(120m, "PEN", InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, 100, 8, 5000, true, "Condiciones acordadas", DateTime.UtcNow.AddDays(7), "BASIC", 140m);
        Assert.That((await proposals.ProposeAsync(other.PublicId, first.Value.Id, proposalInput)).Status, Is.False);
        var published = await proposals.ProposeAsync(holder.PublicId, first.Value.Id, proposalInput);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(published.Status, Is.True);
            Assert.That(published.Value.RenewalPrice, Is.EqualTo(140m));
            Assert.That((await proposals.ProposeAsync(holder.PublicId, first.Value.Id, proposalInput with { RenewalPrice = -1 })).Status, Is.False);
        }
        var proposalRepeated = await proposals.ProposeAsync(holder.PublicId, first.Value.Id, proposalInput);
        Assert.That(proposalRepeated.Value.Id, Is.EqualTo(published.Value.Id));
        var reviewed = await proposals.ProposeAsync(holder.PublicId, first.Value.Id, proposalInput with { Price = 130m });
        Assert.That(reviewed.Value.Version, Is.EqualTo(2));
        var proposalTray = await platform.ListAsync(holder.PublicId, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(proposalTray.Value.Single().Status, Is.EqualTo("proposal"));
            Assert.That(proposalTray.Value.Single().CurrentProposal.Version, Is.EqualTo(2));
        }
        var history = await proposals.HistoryAsync(10, holder.PublicId, first.Value.Id, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Value.Select(x => x.Version), Is.EqualTo(ExpectedVersions));
            Assert.That(history.Value[1].ReplacedAt, Is.Not.Null);
            Assert.That((await proposals.HistoryAsync(10, holder.PublicId, first.Value.Id, 2, 20)).Value.Single().Version, Is.EqualTo(1));
            Assert.That((await proposals.HistoryAsync(20, other.PublicId, first.Value.Id, 0, 20)).Value, Is.Empty);
            Assert.That((await proposals.HistoryAsync(10, other.PublicId, first.Value.Id, 0, 20)).Status, Is.False);
            Assert.That((await proposals.AcceptAsync(10, holder.PublicId, published.Value.Id, true)).Status, Is.False);
        }
        published = reviewed;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await proposals.GetAsync(20, other.PublicId, first.Value.Id)).Status, Is.False);
            Assert.That((await proposals.GetAsync(10, holder.PublicId, first.Value.Id)).Value.Price, Is.EqualTo(130m));
            Assert.That((await proposals.AcceptAsync(10, holder.PublicId, published.Value.Id, false)).Status, Is.False);
            Assert.That((await proposals.AcceptAsync(20, other.PublicId, published.Value.Id, true)).Status, Is.False);
        }
        var accepted = await proposals.AcceptAsync(10, holder.PublicId, published.Value.Id, true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(accepted.Status, Is.True);
            Assert.That(accepted.Value.AcceptedAt, Is.Not.Null);
            Assert.That((await service.WithdrawAsync(10, holder.PublicId, first.Value.Id)).Status, Is.False);
            Assert.That((await platform.ListAsync(holder.PublicId, 0, 20)).Value.Single().Status, Is.EqualTo("accepted"));
            Assert.That((await proposals.ProposeAsync(holder.PublicId, first.Value.Id, proposalInput with { Price = 140m })).Status, Is.False);
            Assert.That((await proposals.AcceptAsync(10, holder.PublicId, published.Value.Id, true)).Status, Is.True);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.custom-plan.accept"), Is.EqualTo(1));
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.Zero);
        }
        db.Subscriptions.Add(new Subscription { AccountId = 1, PlanId = 2, Status = InvoiceSystemPE.Common.Enums.SubscriptionStatus.Test, StartDate = DateTime.UtcNow.AddDays(-1) });
        await db.SaveChangesAsync();
        var orderKey = Guid.NewGuid();
        var order = await proposals.CreateOrderAsync(10, holder.PublicId, published.Value.Id, orderKey);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(order.Status, Is.True);
            Assert.That(order.Value.Amount, Is.EqualTo(130m));
            Assert.That(order.Value.MaxCompanies, Is.EqualTo(100));
            Assert.That((await proposals.CreateOrderAsync(10, holder.PublicId, published.Value.Id, orderKey)).Value.PublicId, Is.EqualTo(order.Value.PublicId));
            Assert.That((await proposals.CreateOrderAsync(20, other.PublicId, published.Value.Id, Guid.NewGuid())).Status, Is.False);
            Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.EqualTo(1));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
        var persistedOrder = await db.Set<SubscriptionOrder>().SingleAsync();
        persistedOrder.Amount = 1;
        await db.SaveChangesAsync();
        var attempt = new PaymentAttempt { SubscriptionOrderId = persistedOrder.Id, AcceptedBy = holder.PublicId, AcceptedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await new PaymentAttemptRepository(db).ReserveAsync(1, attempt), Is.EqualTo(InvoiceSystemPE.Domain.Models.PaymentReservationResult.ExistsPendingOtherOrder));
            Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
        }
        persistedOrder.Amount = 130;
        await db.SaveChangesAsync();
        var terms = new CheckoutTerms(order.Value.PlanCode, order.Value.Cycle, order.Value.Amount, order.Value.MaxCompanies, order.Value.MaxUsers, order.Value.MaxMonthlyDocuments, order.Value.AllowsApi);
        if (method == 1)
        {
            var charges = new TokenizedChargesService(new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), null, null, new TestChargeGateway(), new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
            var result = await charges.CreateAsync(10, holder.PublicId, order.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = terms });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.True, result.Message);
                Assert.That(result.Value.Payment, Is.Not.Null);
            }
            Assert.That(result.Value.Payment.ApplicationPending, Is.False);
        }
        else if (method == 2)
        {
            var storage = new TestStore();
            var repoVoucher = new TransferVoucherRepository(db, storage);
            var vouchers = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repoVoucher, new CouponRepository(db), null, null, new TestScanner(), new InvoiceSystemPE.Domain.Models.TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
            var content = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            var received = await vouchers.RegisterAsync(10, holder.PublicId, order.Value.PublicId, TestDestination, true, terms, content);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(received.Status, Is.True, received.Message);
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
            }
            other.MfaEnabled = true;
            db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = other.Id, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsResolve });
            await db.SaveChangesAsync();
            var entity = await db.Set<FinancialInstitution>().SingleAsync(x => x.Code == "BANCO");
            var savedVoucher = await db.Set<TransferVoucher>().Include(x => x.TransferDestination).SingleAsync(x => x.PublicId == received.Value.PublicId);
            Assert.That(savedVoucher.TransferDestination?.FinancialInstitutionId, Is.EqualTo(entity.Id), "La entidad debe coincidir con el destino registrado.");
            var resolved = await repoVoucher.ResolveAsync(received.Value.PublicId, other.PublicId, true, "Pago confirmado", entity.Id, new string('A', 64), 130m, DateTime.UtcNow);
            Assert.That(resolved, Is.EqualTo(InvoiceSystemPE.Domain.Models.VoucherResolutionResult.Resolved));
        }
        else
        {
            var checkout = new CheckoutService(new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), null, null, new TestGateway(), new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
            var prepared = await checkout.PrepareAsync(10, holder.PublicId, order.Value.PublicId, new CheckoutRequest("51999999999", true, terms));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(prepared.Status, Is.True, prepared.Message);
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
            }
            var verified = await checkout.VerifyPaymentAsync(10, holder.PublicId, order.Value.PublicId);
            Assert.That(verified.Status, Is.True, verified.Message);
        }
        var period = await db.Set<SubscriptionPeriod>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.MaxCompanies, Is.EqualTo(100));
            Assert.That(period.CustomProposalId, Is.Not.Null);
            Assert.That(period.MaxUsers, Is.EqualTo(8));
            Assert.That(period.MaxMonthlyDocuments, Is.EqualTo(5000));
            Assert.That(period.AllowsApi, Is.True);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(method == 2 ? 0 : 1));
        }

        var renewalCard = new PaymentCard { AccountId = 1, IdempotencyKey = Guid.NewGuid(), Status = PaymentCardStatus.Active, ProtectedCard = "encrypted", TermsVersion = "v1" };
        db.Add(renewalCard);
        await db.SaveChangesAsync();
        var renewalTerms = new InvoiceSystemPE.Domain.Models.PaymentCardOptions { RenewalTermsVersion = "v1", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de renovación" };
        var authorizations = new RenewalAuthorizationService(new CompanyRepository(db), new SecurityRepository(db), new RenewalAuthorizationRepository(db), renewalTerms, TimeProvider.System);
        var renewalRequest = new RenewalAuthorizationRequest(renewalCard.PublicId, "BASIC", InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, 140, "PEN", "v1", true, renewalTerms.RenewalConditionFingerprint());
        var persistedRenewalProposal = await db.Set<CustomPlanProposal>().SingleAsync(x => x.Id == period.CustomProposalId);
        persistedRenewalProposal.RenewalPrice = null;
        await db.SaveChangesAsync();
        Assert.That((await authorizations.AuthorizeAsync(10, holder.PublicId, renewalRequest)).Status, Is.False);
        persistedRenewalProposal.RenewalPrice = 140;
        await db.SaveChangesAsync();
        Assert.That((await authorizations.AuthorizeAsync(10, holder.PublicId, renewalRequest with { MaxAmount = 39 })).Status, Is.False);
        var renewalAuthorized = await authorizations.AuthorizeAsync(10, holder.PublicId, renewalRequest);
        Assert.That(renewalAuthorized.Status, Is.True, renewalAuthorized.Message);
        var renewalCompanyRepository = new CompanyRepository(db);
        var renewalSecurityRepository = new SecurityRepository(db);
        var renewalSubscriptionRepository = new SubscriptionRepository(db);
        var renewalCoupons = new CouponRepository(db);
        var renewalProjection = new RenewalProjectionService(renewalCompanyRepository, renewalSecurityRepository, renewalSubscriptionRepository, new RenewalAuthorizationRepository(db), new ChangeQuoteService(renewalCompanyRepository, renewalSecurityRepository, renewalSubscriptionRepository, TimeProvider.System, renewalCoupons), renewalCoupons, renewalTerms);
        var customRenewal = await renewalProjection.QueryAsync(10, holder.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(customRenewal.Status, Is.True, customRenewal.Message);
            Assert.That(customRenewal.Value.PeriodPrice, Is.EqualTo(140m));
            Assert.That(customRenewal.Value.AvailableAutomaticCharge, Is.False);
            Assert.That((await authorizations.RevokeAsync(10, holder.PublicId)).Status, Is.True);
        }

        var changeRequest = await service.RegisterAsync(10, holder.PublicId, input with { IdempotencyKey = Guid.NewGuid() });
        var changeOffer = await proposals.ProposeAsync(holder.PublicId, changeRequest.Value.Id, proposalInput with { Price = 150m });
        Assert.That((await proposals.AcceptAsync(10, holder.PublicId, changeOffer.Value.Id, true)).Status, Is.True);

        var customQuoter = new ImmediateProposalQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), new CustomPlanRequestRepository(db), TimeProvider.System);
        var simulation = await customQuoter.QueryAsync(10, holder.PublicId, changeRequest.Value.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(simulation.Status, Is.True, simulation.Message);
            Assert.That(simulation.Value.ProposalId, Is.EqualTo(changeOffer.Value.Id));
            Assert.That(simulation.Value.ReferentialAmount, Is.EqualTo(simulation.Value.ProportionalCost - simulation.Value.ConsumedNotCredit));
            Assert.That((await customQuoter.QueryAsync(20, other.PublicId, changeRequest.Value.Id)).Status, Is.False);
        }
        var persistedOffer = await db.Set<CustomPlanProposal>().SingleAsync(x => x.PublicId == changeOffer.Value.Id);
        persistedOffer.MaxCompanies = 1;
        await db.SaveChangesAsync();
        Assert.That((await customQuoter.QueryAsync(10, holder.PublicId, changeRequest.Value.Id)).Status, Is.False);
        persistedOffer.MaxCompanies = 100;
        await db.SaveChangesAsync();
        var changePassword = Guid.NewGuid();
        InvoiceSystemPE.Application.Shared.ApiResponse<SubscriptionOrderDetail> changeOrder;
        if (immediateChange)
        {
            var quoteExpired = new CustomImmediateOrderInput(Guid.NewGuid(), true, simulation.Value with { QueriedAt = simulation.Value.QueriedAt.AddHours(-2) });
            Assert.That((await proposals.CreateImmediateOrderAsync(10, holder.PublicId, quoteExpired)).Status, Is.False);
            var altered = new CustomImmediateOrderInput(changePassword, true, simulation.Value with { ReferentialAmount = simulation.Value.ReferentialAmount + 1 });
            Assert.That((await proposals.CreateImmediateOrderAsync(10, holder.PublicId, altered)).Status, Is.False);
            var orderRequest = new CustomImmediateOrderInput(changePassword, true, simulation.Value);
            changeOrder = await proposals.CreateImmediateOrderAsync(10, holder.PublicId, orderRequest);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changeOrder.Status, Is.True, changeOrder.Message);
                Assert.That((await proposals.CreateImmediateOrderAsync(10, holder.PublicId, orderRequest)).Value.PublicId, Is.EqualTo(changeOrder.Value.PublicId));
                Assert.That(changeOrder.Value.ChangeOnFinish, Is.False);
                Assert.That(changeOrder.Value.ProposedStart, Is.EqualTo(simulation.Value.QueriedAt));
            }
        }
        else
        {
            changeOrder = await proposals.CreateOrderAsync(10, holder.PublicId, changeOffer.Value.Id, changePassword);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changeOrder.Status, Is.True, changeOrder.Message);
                Assert.That(changeOrder.Value.ChangeOnFinish, Is.True);
                Assert.That(changeOrder.Value.ProposedStart, Is.EqualTo(period.End));
            }
        }
        var companyRepository = new CompanyRepository(db);
        var securityRepository = new SecurityRepository(db);
        var subscriptionRepository = new SubscriptionRepository(db);
        var paymentOptions = new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 };
        var orderManager = new SubscriptionOrderService(companyRepository, securityRepository, subscriptionRepository, new SubscriptionOrderRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), null, null, paymentOptions, TimeProvider.System);
        var changeTerms = new CheckoutTerms(changeOrder.Value.PlanCode, changeOrder.Value.Cycle, changeOrder.Value.Amount, changeOrder.Value.MaxCompanies, changeOrder.Value.MaxUsers, changeOrder.Value.MaxMonthlyDocuments, changeOrder.Value.AllowsApi);
        if (method == 1)
        {
            var changeCharges = new TokenizedChargesService(companyRepository, securityRepository, new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), null, orderManager, new TestChargeGateway(), paymentOptions, TimeProvider.System);
            var changeCharge = await changeCharges.CreateAsync(10, holder.PublicId, changeOrder.Value.PublicId, new TokenizedChargeRequest { Token = "tkn_test_ficticio", AcceptsTerms = true, Terms = changeTerms });
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changeCharge.Status, Is.True, changeCharge.Message);
                Assert.That(changeCharge.Value.Payment.ApplicationPending, Is.False);
            }
        }
        else if (method == 2)
        {
            var voucherRepository = new TransferVoucherRepository(db, new TestStore());
            var changeVouchers = new TransferVoucherService(companyRepository, securityRepository, new PaymentAttemptRepository(db), voucherRepository, new CouponRepository(db), null, orderManager, new TestScanner(), new InvoiceSystemPE.Domain.Models.TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, paymentOptions, TimeProvider.System);
            var changeReceived = await changeVouchers.RegisterAsync(10, holder.PublicId, changeOrder.Value.PublicId, TestDestination, true, changeTerms, [137, 80, 78, 71, 13, 10, 26, 10]);
            Assert.That(changeReceived.Status, Is.True, changeReceived.Message);
            var changeResolved = await voucherRepository.ResolveAsync(changeReceived.Value.PublicId, other.PublicId, true, "Pago confirmado", 1, new string('B', 64), changeOrder.Value.Amount, DateTime.UtcNow);
            Assert.That(changeResolved, Is.EqualTo(InvoiceSystemPE.Domain.Models.VoucherResolutionResult.Resolved));
        }
        else
        {
            var changeCheckout = new CheckoutService(companyRepository, securityRepository, new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), null, orderManager, new TestGateway(), paymentOptions, TimeProvider.System);
            var changePrepared = await changeCheckout.PrepareAsync(10, holder.PublicId, changeOrder.Value.PublicId, new CheckoutRequest("51999999999", true, changeTerms));
            Assert.That(changePrepared.Status, Is.True, changePrepared.Message);
            var changePayment = await changeCheckout.VerifyPaymentAsync(10, holder.PublicId, changeOrder.Value.PublicId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changePayment.Status, Is.True, changePayment.Message);
                Assert.That(changePayment.Value.ApplicationPending, Is.False);
            }
        }
        var next = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.Id != period.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(next.Start, Is.EqualTo(immediateChange ? simulation.Value.QueriedAt : period.End));
            Assert.That(next.Amount, Is.EqualTo(immediateChange ? simulation.Value.ReferentialAmount : 150m));
            Assert.That(next.MaxCompanies, Is.EqualTo(100));
        }

        var otherRequest = await service.RegisterAsync(10, holder.PublicId, input with { IdempotencyKey = Guid.NewGuid() });
        var otherProposal = await proposals.ProposeAsync(holder.PublicId, otherRequest.Value.Id, proposalInput);
        var expired = await db.Set<CustomPlanProposal>().SingleAsync(x => x.PublicId == otherProposal.Value.Id);
        expired.ExpiresAt = DateTime.UtcNow.AddSeconds(-1);
        await db.SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await proposals.AcceptAsync(10, holder.PublicId, expired.PublicId, true)).Status, Is.False);
            Assert.That(expired.AcceptedAt, Is.Null);
        }
        var expiredItems = await platform.ListAsync(holder.PublicId, 0, 20);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(expiredItems.Value.Single(x => x.Request.Id == otherRequest.Value.Id).Status, Is.EqualTo("expired"));
            Assert.That((await service.WithdrawAsync(20, other.PublicId, otherRequest.Value.Id)).Status, Is.False);
            Assert.That((await service.WithdrawAsync(10, holder.PublicId, otherRequest.Value.Id)).Status, Is.True);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.WithdrawAsync(10, holder.PublicId, otherRequest.Value.Id)).Status, Is.True);
            Assert.That((await proposals.ProposeAsync(holder.PublicId, otherRequest.Value.Id, proposalInput)).Status, Is.False);
            Assert.That((await platform.ListAsync(holder.PublicId, 0, 20)).Value.Single(x => x.Request.Id == otherRequest.Value.Id).Status, Is.EqualTo("withdrawn"));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.custom-plan.withdraw"), Is.EqualTo(1));
        }
    }

    /// <summary>Una propuesta gratuita se aplica una sola vez sin crear un pago y puede evolucionar a un plan pagado.</summary>
    [Test]
    public async Task Proposal_free_creates_period_without_payment_and_remains_idempotent()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var holder = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Active = true, MfaEnabled = true };
        var account = new Account { Id = 1, Active = true };
        var plan = new SubscriptionPlan { Id = 2, Code = "BASIC", Name = "Básico", MonthlyPrice = 39, AnnualPrice = 390, Active = true };
        var request = new CustomPlanRequest { Account = account, RequestedBy = holder.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 2, MonthlyDocuments = 100 };
        var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 0, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, MaxCompanies = 2, MaxUsers = 2, MaxDocuments = 100, Terms = "Mes de cortesía", Version = 1, ExpiresAt = DateTime.UtcNow.AddDays(1), AcceptedAt = DateTime.UtcNow.AddMinutes(-1), AcceptedBy = holder.PublicId };
        db.AddRange(proposal, holder, new PlatformUserPermission { User = holder, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure }, new Company { Id = 10, Account = account }, new AccountUser { Account = account, User = holder, IsOwner = true }, new Subscription { Account = account, Plan = plan, Status = InvoiceSystemPE.Common.Enums.SubscriptionStatus.Test, StartDate = DateTime.UtcNow.AddDays(-1) });
        await db.SaveChangesAsync();
        var service = new CustomProposalService(new CustomPlanRequestRepository(db), new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new SubscriptionRepository(db), new PaymentApplicationRepository(db), new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var order = await service.CreateOrderAsync(10, holder.PublicId, proposal.PublicId, Guid.NewGuid());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(order.Status, Is.True, order.Message);
            Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, order.Value.PublicId, false)).Status, Is.False);
            Assert.That((await service.ApplyFreeAsync(10, Guid.NewGuid(), order.Value.PublicId, true)).Status, Is.False);
            Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, order.Value.PublicId, true)).Status, Is.True);
        }
        Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, order.Value.PublicId, true)).Status, Is.True);
        var period = await db.Set<SubscriptionPeriod>().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Amount, Is.Zero);
            Assert.That(period.MaxCompanies, Is.EqualTo(2));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.custom-plan.apply-free"), Is.EqualTo(1));
        }
        var quote = new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System, new CouponRepository(db));
        plan.MonthlyPrice = 59;
        db.Plans.Add(new SubscriptionPlan { Id = 3, Code = "PRO", Name = "Pro", MonthlyPrice = 79, Active = true });
        await db.SaveChangesAsync();
        var improvement = await quote.QueryAsync(10, holder.PublicId, new ChangeQuoteRequest("PRO", InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(improvement.Status, Is.True, improvement.Message);
            Assert.That(improvement.Value.ConsumedNotCredit, Is.Zero);
        }

        var requests = new CustomPlanRequestService(new CompanyRepository(db), new SecurityRepository(db), new CustomPlanRequestRepository(db), TimeProvider.System);
        var nextRequest = await requests.RegisterAsync(10, holder.PublicId, new CustomPlanRequestInput(Guid.NewGuid(), 2, 2, 100, false, "Segundo período"));
        var nextProposal = await service.ProposeAsync(holder.PublicId, nextRequest.Value.Id, new CustomProposalInput(0, "PEN", InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, 2, 2, 100, false, "Cortesía al finalizar", DateTime.UtcNow.AddDays(1), "BASIC"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nextProposal.Status, Is.True, nextProposal.Message);
            Assert.That((await service.AcceptAsync(10, holder.PublicId, nextProposal.Value.Id, true)).Status, Is.True);
        }
        var nextOrder = await service.CreateOrderAsync(10, holder.PublicId, nextProposal.Value.Id, Guid.NewGuid());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nextOrder.Status, Is.True, nextOrder.Message);
            Assert.That(nextOrder.Value.ChangeOnFinish, Is.True);
            Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, nextOrder.Value.PublicId, true)).Status, Is.True);
        }
        Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, nextOrder.Value.PublicId, true)).Status, Is.True);
        var next = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.Id != period.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(next.Start, Is.EqualTo(period.End));
            Assert.That(next.Amount, Is.Zero);
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una mejora inmediata que redondea a cero se aplica sin crear pago y conserva el historial.</summary>
    [Test]
    public async Task Improvement_immediate_rounded_to_zero_not_creates_payment()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        var now = DateTime.UtcNow;
        var holder = new AppUser { Id = 1, PublicId = Guid.NewGuid(), Active = true, MfaEnabled = true };
        var account = new Account { Id = 1, Active = true };
        var plan = new SubscriptionPlan { Id = 2, Code = "BASIC", Name = "Básico", MonthlyPrice = 39, AnnualPrice = 390, Active = true };
        var previous = new Subscription { Account = account, Plan = plan, Status = InvoiceSystemPE.Common.Enums.SubscriptionStatus.Active, StartDate = now.AddDays(-30), EndDate = now.AddSeconds(120) };
        var period = new SubscriptionPeriod { Account = account, Subscription = previous, PlanCode = plan.Code, PlanName = plan.Name, Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Amount = 39, ValueForCredit = 39, CycleReferencePrice = 39, Currency = "PEN", Start = previous.StartDate, End = previous.EndDate.Value };
        var request = new CustomPlanRequest { Account = account, RequestedBy = holder.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 2, MonthlyDocuments = 100 };
        var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 59, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Mejora", Version = 1, ExpiresAt = now.AddDays(1), AcceptedAt = now.AddMinutes(-1), AcceptedBy = holder.PublicId };
        db.AddRange(period, proposal, holder, new Company { Id = 10, Account = account }, new AccountUser { Account = account, User = holder, IsOwner = true });
        await db.SaveChangesAsync();
        var repository = new CustomPlanRequestRepository(db);
        var companies = new CompanyRepository(db);
        var security = new SecurityRepository(db);
        var simulator = new ImmediateProposalQuoteService(companies, security, new SubscriptionRepository(db), repository, TimeProvider.System);
        var quote = await simulator.QueryAsync(10, holder.PublicId, request.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(quote.Status, Is.True, quote.Message);
            Assert.That(quote.Value.ReferentialAmount, Is.Zero);
        }
        var service = new CustomProposalService(repository, companies, security, new UserRepository(db), new SubscriptionRepository(db), new PaymentApplicationRepository(db), new InvoiceSystemPE.Domain.Models.CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var order = await service.CreateImmediateOrderAsync(10, holder.PublicId, new CustomImmediateOrderInput(Guid.NewGuid(), true, quote.Value));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(order.Status, Is.True, order.Message);
            Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, order.Value.PublicId, true)).Status, Is.True);
        }
        Assert.That((await service.ApplyFreeAsync(10, holder.PublicId, order.Value.PublicId, true)).Status, Is.True);
        var newItem = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.Id != period.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newItem.Amount, Is.Zero);
            Assert.That(newItem.Start, Is.EqualTo(quote.Value.QueriedAt));
            Assert.That(newItem.End, Is.EqualTo(period.End));
            Assert.That(previous.EndDate, Is.EqualTo(newItem.Start));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Dos aplicaciones simultáneas conservan el período pagado y programan un único período gratuito.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Period_free_scheduled_is_unique_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "cuenta@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var paidOrder = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = "Monthly", Amount = 39, IdempotencyKey = Guid.NewGuid() };
            var paidAttempt = new PaymentAttempt { Order = paidOrder, ProviderReference = "ord_test_original", AcceptedBy = holder.PublicId, AcceptedAt = now.AddDays(-2), ExpiresAt = now.AddDays(-1) };
            var payment = new VerifiedPayment { PaymentAttempt = paidAttempt, ProviderReference = "ord_test_original", Amount = 39, Currency = "PEN", VerifiedAt = now.AddDays(-1) };
            var subscription = new Subscription { Account = account, Plan = plan, Status = InvoiceSystemPE.Common.Enums.SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
            var period = new SubscriptionPeriod { Account = account, Subscription = subscription, VerifiedPayment = payment, PlanCode = plan.Code, PlanName = plan.Name, Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Amount = 39, ValueForCredit = 39, CycleReferencePrice = 39, Currency = "PEN", Start = subscription.StartDate, End = subscription.EndDate.Value };
            var request = new CustomPlanRequest { Account = account, RequestedBy = holder.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 2, MonthlyDocuments = 100, RequestedAt = now };
            var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 0, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Cortesía", Version = 1, ExpiresAt = now.AddDays(1), CreatedAt = now, CreatedBy = holder.PublicId, AcceptedAt = now, AcceptedBy = holder.PublicId };
            db.AddRange(period, proposal, new AccountUser { Account = account, User = holder, IsOwner = true });
            await db.SaveChangesAsync();
            var order = await new CustomPlanRequestRepository(db).CreateOrderAsync(account.Id, proposal.PublicId, holder.PublicId, Guid.NewGuid(), now);
            Assert.That(order, Is.Not.Null);
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var results = await Task.WhenAll(new PaymentApplicationRepository(first).ApplyFreeProposalAsync(account.Id, order.PublicId, holder.PublicId, now), new PaymentApplicationRepository(second).ApplyFreeProposalAsync(account.Id, order.PublicId, holder.PublicId, now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0], Is.Not.Null);
                Assert.That(results[1].Id, Is.EqualTo(results[0].Id));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0].Start, Is.EqualTo(period.End));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.AccountId == account.Id), Is.EqualTo(2));
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.EqualTo(1));
                Assert.That((await db.Set<SubscriptionPeriod>().AsNoTracking().SingleAsync(x => x.Id == period.Id)).Amount, Is.EqualTo(39));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos procesos crean y aplican una mejora inmediata una sola vez en SQL.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Improvement_immediate_and_payment_concurrent_are_unique_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "cuenta@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var paidOrder = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = "Monthly", Amount = 39, IdempotencyKey = Guid.NewGuid() };
            var paidAttempt = new PaymentAttempt { Order = paidOrder, ProviderReference = "ord_test_original", AcceptedBy = holder.PublicId, AcceptedAt = now.AddDays(-2), ExpiresAt = now.AddDays(-1) };
            var payment = new VerifiedPayment { PaymentAttempt = paidAttempt, ProviderReference = "ord_test_original", Amount = 39, Currency = "PEN", VerifiedAt = now.AddDays(-1) };
            var subscription = new Subscription { Account = account, Plan = plan, Status = InvoiceSystemPE.Common.Enums.SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
            var period = new SubscriptionPeriod { Account = account, Subscription = subscription, VerifiedPayment = payment, PlanCode = plan.Code, PlanName = plan.Name, Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Amount = 39, ValueForCredit = 39, CycleReferencePrice = 39, Currency = "PEN", Start = subscription.StartDate, End = subscription.EndDate.Value };
            var request = new CustomPlanRequest { Account = account, RequestedBy = holder.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 2, MonthlyDocuments = 100, RequestedAt = now };
            var proposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 59, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Cortesía", Version = 1, ExpiresAt = now.AddDays(1), CreatedAt = now, CreatedBy = holder.PublicId, AcceptedAt = now, AcceptedBy = holder.PublicId };
            db.AddRange(period, proposal, new AccountUser { Account = account, User = holder, IsOwner = true });
            await db.SaveChangesAsync();
            var calculation = CustomImprovementCalculation.Calculate(period, proposal, now);
            Assert.That(calculation, Is.Not.Null);
            var quote = new InvoiceSystemPE.Domain.Models.ImmediateCustomOrderRequest(account.Id, proposal.PublicId, holder.PublicId, Guid.NewGuid(), now, period.End, proposal.Price, calculation.Value.Credit, calculation.Value.Cost, calculation.Value.Cost - calculation.Value.Credit, now.AddMinutes(30));
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var orders = await Task.WhenAll(new CustomPlanRequestRepository(first).CreateImmediateOrderAsync(quote, now), new CustomPlanRequestRepository(second).CreateImmediateOrderAsync(quote, now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(orders[0], Is.Not.Null);
                Assert.That(orders[1].Id, Is.EqualTo(orders[0].Id));
            }
            PaymentAttempt NewAttempt()
            {
                return new PaymentAttempt { SubscriptionOrderId = orders[0].Id, AcceptedBy = holder.PublicId, AcceptedAt = now, ExpiresAt = now.AddMinutes(30) };
            }

            await using var oneReservation = new AppDbContext(options, new CurrentCompany());
            await using var twoReservation = new AppDbContext(options, new CurrentCompany());
            var reservations = await Task.WhenAll(new PaymentAttemptRepository(oneReservation).ReserveAsync(account.Id, NewAttempt()), new PaymentAttemptRepository(twoReservation).ReserveAsync(account.Id, NewAttempt())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservations.Count(x => x == InvoiceSystemPE.Domain.Models.PaymentReservationResult.Created), Is.EqualTo(1));
                Assert.That(reservations.Count(x => x == InvoiceSystemPE.Domain.Models.PaymentReservationResult.ExistsSameOrder), Is.EqualTo(1));
            }
            var attempt = await db.Set<PaymentAttempt>().SingleAsync(x => x.SubscriptionOrderId == orders[0].Id);
            attempt.ProviderReference = "ord_test_cambio";
            var changePayment = new VerifiedPayment { PaymentAttempt = attempt, ProviderReference = "ord_test_cambio", Amount = orders[0].Amount, Currency = "PEN", VerifiedAt = now };
            db.Add(changePayment);
            await db.SaveChangesAsync();

            // La devolución se conoce después de reservar y registrar el nuevo pago.
            await db.Set<VerifiedPayment>().Where(x => x.Id == payment.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.ReturnedCents, 100));
            await using (var review = new AppDbContext(options, new CurrentCompany()))
            {
                Assert.That(await new PaymentApplicationRepository(review).ApplyChangeAsync(account.Id, changePayment.Id, now), Is.Null);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await db.Set<VerifiedPayment>().AsNoTracking().AnyAsync(x => x.Id == changePayment.Id), Is.True);
                Assert.That(await db.Set<SubscriptionPeriod>().AsNoTracking().CountAsync(x => x.AccountId == account.Id), Is.EqualTo(1));
            }
            // Restablece solo los datos de la base temporal para verificar el caso sin devolución.
            await db.Set<VerifiedPayment>().Where(x => x.Id == payment.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.ReturnedCents, 0));
            await using var thirdParty = new AppDbContext(options, new CurrentCompany());
            await using var fourth = new AppDbContext(options, new CurrentCompany());
            var results = await Task.WhenAll(new PaymentApplicationRepository(thirdParty).ApplyChangeAsync(account.Id, changePayment.Id, now), new PaymentApplicationRepository(fourth).ApplyChangeAsync(account.Id, changePayment.Id, now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0], Is.Not.Null);
                Assert.That(results[1].Id, Is.EqualTo(results[0].Id));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0].Start, Is.EqualTo(now));
                Assert.That(results[0].End, Is.EqualTo(period.End));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.AccountId == account.Id), Is.EqualTo(2));
                Assert.That(await db.Set<SubscriptionOrder>().CountAsync(x => x.CustomProposalId == proposal.Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>La publicación y la aceptación simultáneas no permiten aceptar una versión reemplazada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Review_and_acceptance_concurrent_keep_one_version()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "cuenta@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            var request = new CustomPlanRequest { Account = account, RequestedBy = holder.PublicId, IdempotencyKey = Guid.NewGuid(), Companies = 2, Users = 2, MonthlyDocuments = 100, RequestedAt = DateTime.UtcNow };
            db.AddRange(request, new AccountUser { Account = account, User = holder, IsOwner = true }, new PlatformUserPermission { User = holder, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure });
            await db.SaveChangesAsync();
            CustomPlanProposal New(decimal price)
            {
                return new CustomPlanProposal { BasePlanId = 2, BasePlanCode = "BASIC", BasePlanName = "Básico", Price = price, Currency = "PEN", Cycle = InvoiceSystemPE.Common.Enums.BillingCycle.Monthly, Terms = "Condiciones de prueba", ExpiresAt = DateTime.UtcNow.AddDays(1), CreatedAt = DateTime.UtcNow, CreatedBy = holder.PublicId };
            }

            var expired = New(40);
            expired.ExpiresAt = DateTime.UtcNow.AddSeconds(-1);
            Assert.That(await new CustomPlanRequestRepository(db).ProposeAsync(request.PublicId, expired), Is.Null);
            var previousPrice = await db.Plans.Where(x => x.Id == 2).Select(x => x.MonthlyPrice).SingleAsync();
            await db.Plans.Where(x => x.Id == 2).ExecuteUpdateAsync(x => x.SetProperty(p => p.MonthlyPrice, 0));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new CustomPlanRequestRepository(db).ProposeAsync(request.PublicId, New(45)), Is.Null);
                Assert.That(await db.Set<CustomPlanProposal>().CountAsync(), Is.Zero);
            }
            await db.Plans.Where(x => x.Id == 2).ExecuteUpdateAsync(x => x.SetProperty(p => p.MonthlyPrice, previousPrice));

            var published = await new CustomPlanRequestRepository(db).ProposeAsync(request.PublicId, New(50));
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var review = new CustomPlanRequestRepository(first).ProposeAsync(request.PublicId, New(60));
            var acceptance = new CustomPlanRequestRepository(second).AcceptProposalAsync(account.Id, published.PublicId, holder.PublicId, DateTime.UtcNow);
            await Task.WhenAll((Task)review, acceptance).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await review is not null) ^ (await acceptance is not null), Is.True);
            var versions = await db.Set<CustomPlanProposal>().AsNoTracking().ToListAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(versions.Count(x => x.ReplacedAt is null), Is.EqualTo(1));
                Assert.That(versions.Any(x => x.ReplacedAt is not null && x.AcceptedAt is not null), Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class TestScanner : InvoiceSystemPE.Domain.Interfaces.IFileScanner
    {
        public bool IsConfigured()
        {
            return true;
        }

        public Task<InvoiceSystemPE.Domain.Models.FileScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(InvoiceSystemPE.Domain.Models.FileScanResult.WithoutDetections);
        }
    }

    private sealed class TestStore : InvoiceSystemPE.Domain.Interfaces.IFileStorage
    {
        private readonly Dictionary<string, byte[]> files = [];

        public Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
        {
            files[path] = content;
            return Task.CompletedTask;
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(files.GetValueOrDefault(path));
        }
    }

    private sealed class TestChargeGateway : InvoiceSystemPE.Domain.Interfaces.IChargeGateway
    {
        private InvoiceSystemPE.Domain.Models.GatewayCharge charge;

        public bool Available()
        {
            return true;
        }

        public Task<InvoiceSystemPE.Domain.Models.GatewayCharge> CreateAsync(InvoiceSystemPE.Domain.Models.GatewayChargeRequest request, CancellationToken cancellationToken = default)
        {
            var cents = (long)(request.Amount * 100);
            charge = new InvoiceSystemPE.Domain.Models.GatewayCharge("chr_test_" + Guid.NewGuid().ToString("N"), cents, cents, "PEN", request.OrderId, true, true, false, 0);
            return Task.FromResult(charge);
        }

        public Task<InvoiceSystemPE.Domain.Models.GatewayCharge> QueryAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(charge);
        }
    }

    private sealed class TestGateway : InvoiceSystemPE.Domain.Interfaces.IOrderGateway
    {
        private InvoiceSystemPE.Domain.Models.GatewayOrder order;

        public bool Available()
        {
            return true;
        }

        public string PublicKey()
        {
            return "pk_test_ficticia";
        }

        public Task<InvoiceSystemPE.Domain.Models.GatewayOrder> CreateAsync(InvoiceSystemPE.Domain.Models.GatewayOrderRequest request, CancellationToken cancellationToken = default)
        {
            order = new InvoiceSystemPE.Domain.Models.GatewayOrder("ord_test_" + Guid.NewGuid().ToString("N"), (long)(request.Amount * 100), "PEN", request.OrderId.ToString("N"), "pending");
            return Task.FromResult(order);
        }

        public Task<InvoiceSystemPE.Domain.Models.GatewayOrder> QueryAsync(string reference, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(order with { Status = "paid" });
        }
    }

    private sealed class TestCustomer : InvoiceSystemPE.Domain.Interfaces.ICurrentClient
    {
        public string Ip { get { return null; } }
        public string Browser { get { return null; } }
    }
}