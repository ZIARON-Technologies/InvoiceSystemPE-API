using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica consultas administrativas con el modelo relacional real.</summary>
[TestFixture]
public sealed class PlatformPanelSqlTests
{
    /// <summary>La consulta recupera únicamente los períodos de la cuenta incluso si está inactiva.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task History_of_periods_page_and_isolates_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var first = new Account { Name = "Primera", ContactEmail = "primera@example.invalid", Active = false };
            var second = new Account { Name = "Segunda", ContactEmail = "segunda@example.invalid" };
            var now = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 3; i++)
            {
                var account = i == 2 ? second : first;
                var start = now.AddMonths(i - 2);
                var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = start, EndDate = start.AddMonths(1) };
                var order = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid() };
                var attempt = new PaymentAttempt { Order = order, ExpiresAt = now.AddDays(1) };
                var payment = new VerifiedPayment { PaymentAttempt = attempt, ProviderReference = $"prueba-{i}", Amount = 10 + i, Currency = "PEN", VerifiedAt = now.AddMinutes(i), RequiredReview = i == 1, ReturnedCents = i == 1 ? 100 : 0 };
                var period = new SubscriptionPeriod { Account = account, Subscription = subscription, ChangeOrderWithoutCharge = order, PlanCode = $"PLAN-{i + 1}", PlanName = plan.Name, Cycle = BillingCycle.Monthly, Currency = "PEN", Start = start, End = start.AddMonths(1), Amount = 0 };
                if (i == 0)
                {
                    period.ChangeOrderWithoutCharge = null;
                    period.VerifiedPayment = payment;
                }

                db.AddRange(period, payment);
                db.Add(new TransferVoucher { TransferDestination = new TransferDestination { FinancialInstitution = new FinancialInstitution { Code = $"B-{Guid.NewGuid():N}", Name = $"Banco {Guid.NewGuid():N}" }, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" }, Account = account, Order = order, Path = $"transferencias/prueba-{i}", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = Guid.NewGuid(), ReviewPending = false, Approved = i == 1, ResolvedAt = now.AddMinutes(i), ResolvedBy = Guid.NewGuid(), ResolutionReason = $"Revisión {i}" });
            }

            await db.SaveChangesAsync();
            var repo = new PlatformPanelRepository(db);
            var (Exists, Items, Total) = await repo.ListAccountPeriodsAsync(first.PublicId, 1, 1);
            var page2 = await repo.ListAccountPeriodsAsync(first.PublicId, 2, 1);
            var foreign = await repo.ListAccountPeriodsAsync(second.PublicId, 1, 20);
            var missing = await repo.ListAccountPeriodsAsync(Guid.NewGuid(), 1, 20);
            var payments1 = await repo.ListAccountPaymentsAsync(first.PublicId, 1, 1);
            var payments2 = await repo.ListAccountPaymentsAsync(first.PublicId, 2, 1);
            var foreignPayments = await repo.ListAccountPaymentsAsync(second.PublicId, 1, 20);
            var missingPayments = await repo.ListAccountPaymentsAsync(Guid.NewGuid(), 1, 20);
            var ownOrders = await new SubscriptionOrderRepository(db).ListAsync(first.Id, 1, 20);
            var repoVouchers = new TransferVoucherRepository(db, null);
            var resolvedItems = await repoVouchers.ListResolvedAsync(first.PublicId, null, 1, 1);
            var rejectedItems = await repoVouchers.ListResolvedAsync(first.PublicId, false, 1, 20);
            var approvedItems = await repoVouchers.ListResolvedAsync(first.PublicId, true, 1, 20);
            var foreignItems = await repoVouchers.ListResolvedAsync(second.PublicId, false, 1, 20);
            var futureOrder = new SubscriptionOrder { Account = second, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid() };
            var futureSubscription = new Subscription { Account = second, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(1), EndDate = now.AddMonths(1) };
            db.Add(new SubscriptionPeriod { Account = second, Subscription = futureSubscription, ChangeOrderWithoutCharge = futureOrder, PlanCode = "FUTURO", PlanName = plan.Name, Cycle = BillingCycle.Monthly, Currency = "PEN", Start = futureSubscription.StartDate, End = futureSubscription.EndDate.Value, Amount = 0 });
            await db.SaveChangesAsync();
            var summary = await repo.GetAsync(now);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Exists, Is.True);
                Assert.That(Total, Is.EqualTo(2));
                Assert.That(Items.Single().PlanCode, Is.EqualTo("PLAN-2"));
                Assert.That(page2.Items.Single().PlanCode, Is.EqualTo("PLAN-1"));
                Assert.That(foreign.Items.Single().PlanCode, Is.EqualTo("PLAN-3"));
                Assert.That(missing.Exists, Is.False);
                Assert.That(payments1.Total, Is.EqualTo(2));
                Assert.That(payments1.Items.Single().Amount, Is.EqualTo(11));
                Assert.That(payments1.Items.Single().AppliedPeriod, Is.False);
                Assert.That(payments1.Items.Single().RequiredReview, Is.True);
                Assert.That(payments1.Items.Single().ReturnedCents, Is.EqualTo(100));
                Assert.That(payments2.Items.Single().AppliedPeriod, Is.True);
                Assert.That(foreignPayments.Items.Single().Amount, Is.EqualTo(12));
                Assert.That(missingPayments.Exists, Is.False);
                Assert.That(ownOrders.Total, Is.EqualTo(2));
                Assert.That(ownOrders.Items.Count(x => x.Voucher != null), Is.EqualTo(2));
                Assert.That(ownOrders.Items.Count(x => x.Voucher.Approved == false), Is.EqualTo(1));
                Assert.That(resolvedItems.Total, Is.EqualTo(2));
                Assert.That(resolvedItems.Items.Single().ResolutionReason, Is.EqualTo("Revisión 1"));
                Assert.That(rejectedItems.Items.Single().ResolutionReason, Is.EqualTo("Revisión 0"));
                Assert.That(approvedItems.Items.Single().Approved, Is.True);
                Assert.That(foreignItems.Items.Single().ResolutionReason, Is.EqualTo("Revisión 2"));
                Assert.That(summary.MonthAppliedPeriods, Is.EqualTo(1));
                Assert.That(summary.MonthAppliedPeriodAmount, Is.Zero);
            }

            var sourcePeriod = await db.Set<SubscriptionPeriod>().SingleAsync(x => x.PlanCode == "PLAN-1");
            var improvementPeriod = await db.Set<SubscriptionPeriod>().Include(x => x.ChangeOrderWithoutCharge).SingleAsync(x => x.PlanCode == "PLAN-2");
            var sourcePayment = await db.Set<VerifiedPayment>().Include(x => x.PaymentAttempt).ThenInclude(x => x.Order).SingleAsync(x => x.Id == sourcePeriod.VerifiedPaymentId);
            sourcePayment.PaymentAttempt.Method = PaymentAttemptMethod.TokenizedCharge;
            sourcePayment.PaymentAttempt.ProviderReference = sourcePayment.ProviderReference;
            improvementPeriod.ChangeOrderWithoutCharge.SourcePeriodId = sourcePeriod.Id;
            improvementPeriod.ChangeOrderWithoutCharge.ChangeOnFinish = false;
            improvementPeriod.ChangeOrderWithoutCharge.ProposedCredit = 5;
            await db.SaveChangesAsync();
            var returnedCharge = new InvoiceSystemPE.Domain.Models.GatewayCharge(sourcePayment.ProviderReference, 1000, 0, "PEN", sourcePayment.PaymentAttempt.Order.PublicId, true, true, false, 1000);
            var incidents = new PaymentApplicationRepository(db);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await incidents.RegisterIncidentAsync(returnedCharge, now), Is.True);
                Assert.That((await db.Set<SubscriptionPeriod>().AsNoTracking().SingleAsync(x => x.Id == improvementPeriod.Id)).BlockedByPayment, Is.True);
                Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(first.Id, improvementPeriod.Id), Is.True);
                Assert.That(await new SubscriptionRepository(db).ObservedCreditAsync(second.Id, improvementPeriod.Id), Is.True);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Una reserva que espera el bloqueo de cuenta observa primero la devolución confirmada.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Refund_confirmed_prevents_reserve_improvement_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid" };
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var sourceOrder = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid(), Amount = 39 };
            var sourceAttempt = new PaymentAttempt { Order = sourceOrder, Method = PaymentAttemptMethod.TokenizedCharge, Status = PaymentAttemptStatus.Prepared, ProviderReference = "chr_test_fuente", ExpiresAt = now.AddDays(1) };
            var payment = new VerifiedPayment { PaymentAttempt = sourceAttempt, ProviderReference = "chr_test_fuente", Amount = 39, Currency = "PEN", VerifiedAt = now };
            var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-10), EndDate = now.AddDays(20) };
            var source = new SubscriptionPeriod { Account = account, Subscription = subscription, VerifiedPayment = payment, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly, Currency = "PEN", Start = subscription.StartDate, End = subscription.EndDate.Value, Amount = 39 };
            db.Add(source);
            await db.SaveChangesAsync();
            var holder = Guid.NewGuid();
            db.UserAccounts.Add(new AccountUser { Account = account, User = new AppUser { PublicId = holder, Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true }, IsOwner = true });
            await db.SaveChangesAsync();
            var improvement = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = false, ProposedCredit = 10, Amount = 5, ProposedPeriodPrice = plan.MonthlyPrice, QuoteExpiresAt = now.AddHours(1), ChangeAcceptedAt = now.AddMinutes(-1), ChangeAcceptedBy = holder, MaxCompanies = plan.MaxCompanies, MaxUsers = plan.MaxUsers, MaxMonthlyDocuments = plan.MaxMonthlyDocuments, AllowsApi = plan.AllowsApi };
            db.Add(improvement);
            await db.SaveChangesAsync();

            await using (var blocker = new AppDbContext(options, new CurrentCompany()))
            await using (var contextAttempt = new AppDbContext(options, new CurrentCompany()))
            await using (var holderTx = await blocker.Database.BeginTransactionAsync())
            {
                await blocker.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var attempt = new PaymentAttempt { SubscriptionOrderId = improvement.Id, AcceptedBy = holder, AcceptedAt = now, ExpiresAt = now.AddMinutes(30), Status = PaymentAttemptStatus.Preparing };
                var pendingReservation = new PaymentAttemptRepository(contextAttempt).ReserveAsync(account.Id, attempt);
                await Task.Delay(150);
                Assert.That(pendingReservation.IsCompleted, Is.False);
                await blocker.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, false));
                await holderTx.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(await pendingReservation.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(InvoiceSystemPE.Domain.Models.PaymentReservationResult.ExistsPendingOtherOrder));
                    Assert.That(await db.Set<PaymentAttempt>().AsNoTracking().AnyAsync(x => x.SubscriptionOrderId == improvement.Id), Is.False);
                }
            }
            await db.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, true));

            await using var returns = new AppDbContext(options, new CurrentCompany());
            await using var reservation = new AppDbContext(options, new CurrentCompany());
            await using var transaction = await returns.Database.BeginTransactionAsync();
            await returns.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
            await returns.Set<VerifiedPayment>().Where(x => x.Id == payment.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.ReturnedCents, 100));
            var newAttempt = new PaymentAttempt { SubscriptionOrderId = improvement.Id, AcceptedBy = holder, AcceptedAt = now, ExpiresAt = now.AddMinutes(30), Status = PaymentAttemptStatus.Preparing };
            var pending = new PaymentAttemptRepository(reservation).ReserveAsync(account.Id, newAttempt);
            await Task.Delay(150);
            Assert.That(pending.IsCompleted, Is.False);
            await transaction.CommitAsync();
            var result = await pending.WaitAsync(TimeSpan.FromSeconds(20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(InvoiceSystemPE.Domain.Models.PaymentReservationResult.ExistsPendingOtherOrder));
                Assert.That(await db.Set<PaymentAttempt>().AsNoTracking().AnyAsync(x => x.SubscriptionOrderId == improvement.Id), Is.False);
            }

            var operatorName = new AppUser { Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "ficticio", Active = true, MfaEnabled = true };
            var bank = new FinancialInstitution { Code = "BANCO-PRUEBA", Name = "Banco de prueba", Active = true };
            improvement.ProposedStart = now;
            improvement.ProposedEnd = source.End;
            var voucher = new TransferVoucher { TransferDestination = new TransferDestination { FinancialInstitution = bank, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" }, Account = account, Order = improvement, Path = "transferencias/prueba", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = holder };
            db.AddRange(operatorName, bank, voucher);
            db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { User = operatorName, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsResolve });
            await db.SaveChangesAsync();
            await using (var review = new AppDbContext(options, new CurrentCompany()))
            {
                var voucherResult = await new TransferVoucherRepository(review, null).ResolveAsync(voucher.PublicId, operatorName.PublicId, true, "Abono confirmado", bank.Id, new string('B', 64), improvement.Amount, DateTime.UtcNow);
                Assert.That(voucherResult, Is.EqualTo(InvoiceSystemPE.Domain.Models.VoucherResolutionResult.Conflict));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That((await db.Set<TransferVoucher>().AsNoTracking().SingleAsync(x => x.Id == voucher.Id)).ReviewPending, Is.True);
                Assert.That(await db.Set<SubscriptionPeriod>().AsNoTracking().CountAsync(x => x.AccountId == account.Id), Is.EqualTo(1));
            }
            db.Remove(voucher);
            await db.SaveChangesAsync();

            // En la base aislada, quitar la devolución demuestra que la misma orden cumple los demás requisitos.
            await db.Set<VerifiedPayment>().Where(x => x.Id == payment.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.ReturnedCents, 0));
            await using var control = new AppDbContext(options, new CurrentCompany());
            var freshAttempt = new PaymentAttempt { SubscriptionOrderId = improvement.Id, AcceptedBy = holder, AcceptedAt = now, ExpiresAt = now.AddMinutes(30), Status = PaymentAttemptStatus.Preparing };
            Assert.That(await new PaymentAttemptRepository(control).ReserveAsync(account.Id, freshAttempt), Is.EqualTo(InvoiceSystemPE.Domain.Models.PaymentReservationResult.Created));

            // La eliminación siguiente afecta únicamente a la base temporal de la prueba.
            await db.Set<PaymentAttempt>().Where(x => x.SubscriptionOrderId == improvement.Id).ExecuteDeleteAsync();
            var voucherNew = new TransferVoucher { TransferDestination = new TransferDestination { FinancialInstitution = bank, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" }, Account = account, Order = improvement, Path = "transferencias/otra-prueba", HashSha256 = new string('C', 64), ContentType = "image/png", Size = 8, SentBy = holder };
            db.Add(voucherNew);
            await db.SaveChangesAsync();
            await using var reviewWithoutRefund = new AppDbContext(options, new CurrentCompany());
            var approved = await new TransferVoucherRepository(reviewWithoutRefund, null).ResolveAsync(voucherNew.PublicId, operatorName.PublicId, true, "Abono confirmado", bank.Id, new string('D', 64), improvement.Amount, DateTime.UtcNow);
            Assert.That(approved, Is.EqualTo(InvoiceSystemPE.Domain.Models.VoucherResolutionResult.Resolved));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}