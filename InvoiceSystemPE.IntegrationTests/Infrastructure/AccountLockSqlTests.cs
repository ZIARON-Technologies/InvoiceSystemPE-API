using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Prueba aislada del bloqueo de cuenta con SQL Server LocalDB.</summary>
[TestFixture]
public sealed class AccountLockSqlTests
{
    private sealed class TemporaryStore : IFileStorage
    {
        public Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<byte[]>(null);
        }
    }

    /// <summary>Una orden no se crea cuando el solicitante deja de ser titular mientras espera el bloqueo.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Order_not_creates_if_the_holder_loses_access_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var testPlan = await db.Plans.SingleAsync(x => x.Code == "TRIAL");
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            var company = new Company { Account = account, Ruc = "20131312955", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101" };
            db.AddRange(company, new AccountUser { Account = account, User = holder, IsOwner = true }, new Subscription { Account = account, Plan = testPlan, Status = SubscriptionStatus.Test, StartDate = DateTime.UtcNow.AddDays(-1), TestEnd = DateTime.UtcNow.AddDays(10) });
            await db.SaveChangesAsync();
            await using var lockItem = new AppDbContext(options, new CurrentCompany());
            await using var operation = new AppDbContext(options, new CurrentCompany());
            var companies = new CompanyRepository(operation);
            var security = new SecurityRepository(operation);
            var subscriptions = new SubscriptionRepository(operation);
            var coupons = new CouponRepository(operation);
            var quote = new PlanQuoteService(companies, security, subscriptions, TimeProvider.System);
            var changes = new ChangeQuoteService(companies, security, subscriptions, TimeProvider.System, coupons);
            var service = new SubscriptionOrderService(companies, security, subscriptions, new SubscriptionOrderRepository(operation), new PaymentApplicationRepository(operation), coupons, quote, changes, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
            await using var tx = await lockItem.Database.BeginTransactionAsync();
            await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
            var pending = service.CreateAsync(company.Id, holder.PublicId, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
            await Task.Delay(150);
            Assert.That(pending.IsCompleted, Is.False);
            await lockItem.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, false));
            await tx.CommitAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await pending.WaitAsync(TimeSpan.FromSeconds(20))).Status, Is.False);
                Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.Zero);
            }
            await db.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, true));
            var authorized = await service.CreateAsync(company.Id, holder.PublicId, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(authorized.Status, Is.True, authorized.Message);
                Assert.That(await db.Set<SubscriptionOrder>().CountAsync(), Is.EqualTo(1));
            }
            await using (var acceptanceLock = new AppDbContext(options, new CurrentCompany()))
            await using (var acceptanceTx = await acceptanceLock.Database.BeginTransactionAsync())
            {
                await acceptanceLock.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var acceptance = service.AcceptChangeAsync(company.Id, holder.PublicId, authorized.Value.PublicId, new ChangeAcceptanceRequest(true, authorized.Value));
                await Task.Delay(150);
                Assert.That(acceptance.IsCompleted, Is.False);
                await acceptanceLock.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, false));
                await acceptanceTx.CommitAsync();
                Assert.That((await acceptance.WaitAsync(TimeSpan.FromSeconds(20))).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
            }
            await db.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, true));
            var savedOrder = await db.Set<SubscriptionOrder>().SingleAsync();
            var destination = new TransferDestination { FinancialInstitution = new FinancialInstitution { Code = "BANCO", Name = "Banco" }, Entity = "Banco", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" };
            db.Add(destination);
            await db.SaveChangesAsync();
            await using var priceLock = new AppDbContext(options, new CurrentCompany());
            await using var reservation = new AppDbContext(options, new CurrentCompany());
            await using var load = new AppDbContext(options, new CurrentCompany());
            await using var priceTx = await priceLock.Database.BeginTransactionAsync();
            await priceLock.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
            var attempt = new PaymentAttempt { SubscriptionOrderId = savedOrder.Id, AcceptedBy = holder.PublicId, AcceptedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMinutes(10), Status = PaymentAttemptStatus.Preparing };
            var pendingReservation = new PaymentAttemptRepository(reservation).ReserveAsync(account.Id, attempt);
            var voucher = new TransferVoucher { AccountId = account.Id, SubscriptionOrderId = savedOrder.Id, TransferDestinationId = destination.Id, SentBy = holder.PublicId, Path = "prueba", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8 };
            var pendingVoucher = new TransferVoucherRepository(load, new TemporaryStore()).RegisterAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
            await Task.Delay(150);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(pendingReservation.IsCompleted, Is.False);
                Assert.That(pendingVoucher.IsCompleted, Is.False);
            }
            await priceLock.Plans.Where(x => x.Code == "BASIC").ExecuteUpdateAsync(x => x.SetProperty(plan => plan.MonthlyPrice, 45m));
            await priceTx.CommitAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await pendingReservation.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(PaymentReservationResult.ExistsPendingOtherOrder));
                Assert.That(await pendingVoucher.WaitAsync(TimeSpan.FromSeconds(20)), Is.Null);
                Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.Zero);
                Assert.That(await db.Set<TransferVoucher>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Las confirmaciones concurrentes de un cupón gratuito crean un único período.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Coupon_free_concurrent_applies_one_time_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var testPlan = await db.Plans.SingleAsync(x => x.Code == "TRIAL");
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            db.UserAccounts.Add(new AccountUser { Account = account, User = holder, IsOwner = true });
            db.Subscriptions.Add(new Subscription { Account = account, PlanId = testPlan.Id, Status = SubscriptionStatus.Test, StartDate = now.AddDays(-1), TestEnd = now.AddDays(10) });
            db.Set<PromoCoupon>().Add(new PromoCoupon { Code = "GRATIS", Percentage = 100, ValidFrom = now.AddMinutes(-1), ValidUntil = now.AddHours(1), DurationMonths = 3, MaxUses = 1 });
            await db.SaveChangesAsync();
            var reservation = await new CouponRepository(db).ReserveOrderAsync(new CouponReservationRequest(account.Id, holder.PublicId, "BASIC", BillingCycle.Monthly, "GRATIS", 39, 39, Guid.NewGuid(), now.AddMinutes(30)));
            Assert.That(reservation, Is.Not.Null);
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());

            var periods = await Task.WhenAll(new PaymentApplicationRepository(first).ApplyCouponWithoutChargeAsync(account.Id, reservation.Order.PublicId, holder.PublicId, DateTime.UtcNow), new PaymentApplicationRepository(second).ApplyCouponWithoutChargeAsync(account.Id, reservation.Order.PublicId, holder.PublicId, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periods[0], Is.Not.Null);
                Assert.That(periods[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periods[0].Id, Is.EqualTo(periods[1].Id));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.ChangeOrderWithoutChargeId == reservation.OrderId), Is.EqualTo(1));
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
                Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
            }

            var source = await db.Set<SubscriptionPeriod>().AsNoTracking().SingleAsync(x => x.Id == periods[0].Id);
            var plan = await db.Plans.AsNoTracking().SingleAsync(x => x.Code == "BASIC");
            var renewal = new SubscriptionOrder { AccountId = account.Id, PlanId = plan.Id, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = 0, IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = true, ProposedStart = source.End, ProposedEnd = source.End.AddMonths(1), ProposedCredit = 0, ProposedCost = plan.MonthlyPrice, PromoDiscount = plan.MonthlyPrice, ProposedPeriodPrice = plan.MonthlyPrice, QuoteExpiresAt = DateTime.UtcNow.AddMinutes(5), ChangeAcceptedAt = DateTime.UtcNow, ChangeAcceptedBy = holder.PublicId, MaxCompanies = plan.MaxCompanies, MaxUsers = plan.MaxUsers, MaxMonthlyDocuments = plan.MaxMonthlyDocuments, AllowsApi = plan.AllowsApi };
            db.Set<SubscriptionOrder>().Add(renewal);
            await db.SaveChangesAsync();
            await using var aRenewer = new AppDbContext(options, new CurrentCompany());
            await using var bRenewer = new AppDbContext(options, new CurrentCompany());
            var renewedItems = await Task.WhenAll(new PaymentApplicationRepository(aRenewer).ApplyChangeWithoutChargeAsync(account.Id, renewal.PublicId, holder.PublicId, DateTime.UtcNow), new PaymentApplicationRepository(bRenewer).ApplyChangeWithoutChargeAsync(account.Id, renewal.PublicId, holder.PublicId, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renewedItems[0], Is.Not.Null);
                Assert.That(renewedItems[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renewedItems[0].Id, Is.EqualTo(renewedItems[1].Id));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.ChangeOrderWithoutChargeId == renewal.Id), Is.EqualTo(1));
                Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.renewal.without-charge"), Is.EqualTo(1));
                Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos revisiones simultáneas de una transferencia con cupón generan una sola activación.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Approval_concurrent_of_voucher_with_coupon_is_unique_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var testPlan = await db.Plans.SingleAsync(x => x.Code == "TRIAL");
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            var operatorName = new AppUser { Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            db.UserAccounts.Add(new AccountUser { Account = account, User = holder, IsOwner = true });
            db.Users.Add(operatorName);
            db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { User = operatorName, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsResolve });
            db.Subscriptions.Add(new Subscription { Account = account, PlanId = testPlan.Id, Status = SubscriptionStatus.Test, StartDate = now.AddDays(-1), TestEnd = now.AddDays(10) });
            db.Set<PromoCoupon>().Add(new PromoCoupon { Code = "PROMO", Percentage = 10, ValidFrom = now.AddMinutes(-1), ValidUntil = now.AddHours(1), DurationMonths = 1, MaxUses = 1 });
            var bank = new FinancialInstitution { Code = "BANCO", Name = "Entidad de prueba", Active = true };
            var otherBank = new FinancialInstitution { Code = "BANCO-OTRO", Name = "Otra entidad", Active = true };
            db.Set<FinancialInstitution>().AddRange(bank, otherBank);
            await db.SaveChangesAsync();
            var redemption = await new CouponRepository(db).ReserveOrderAsync(new CouponReservationRequest(account.Id, holder.PublicId, "BASIC", BillingCycle.Monthly, "PROMO", 39, 3.90m, Guid.NewGuid(), now.AddMinutes(30)));
            Assert.That(redemption, Is.Not.Null);
            var storage = new TemporaryStore();
            var destination = new TransferDestination { FinancialInstitution = bank, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" };
            db.Add(destination);
            await db.SaveChangesAsync();
            var voucher = new TransferVoucher { AccountId = account.Id, SubscriptionOrderId = redemption.OrderId, TransferDestinationId = destination.Id, Path = "ficticio", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = holder.PublicId };
            await using (var holderLock = new AppDbContext(options, new CurrentCompany()))
            await using (var recordWithoutHolder = new AppDbContext(options, new CurrentCompany()))
            await using (var holderTx = await holderLock.Database.BeginTransactionAsync())
            {
                await holderLock.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var pending = new TransferVoucherRepository(recordWithoutHolder, storage).RegisterAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
                await Task.Delay(150);
                Assert.That(pending.IsCompleted, Is.False);
                await holderLock.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, false));
                await holderTx.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(await pending.WaitAsync(TimeSpan.FromSeconds(20)), Is.Null);
                    Assert.That(await db.Set<TransferVoucher>().CountAsync(), Is.Zero);
                }
            }
            await db.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, true));

            await using (var destinationLock = new AppDbContext(options, new CurrentCompany()))
            await using (var record = new AppDbContext(options, new CurrentCompany()))
            await using (var transaction = await destinationLock.Database.BeginTransactionAsync())
            {
                await destinationLock.Set<TransferDestination>().FromSql($"SELECT * FROM [Platform].[TransferDestination] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {destination.Id}").SingleAsync();
                var pending = new TransferVoucherRepository(record, storage).RegisterAsync(voucher, [137, 80, 78, 71, 13, 10, 26, 10]);
                await Task.Delay(150);
                Assert.That(pending.IsCompleted, Is.False);
                await destinationLock.Set<TransferDestination>().Where(x => x.Id == destination.Id).ExecuteUpdateAsync(x => x.SetProperty(d => d.Active, false));
                await transaction.CommitAsync();
                Assert.That(await pending.WaitAsync(TimeSpan.FromSeconds(20)), Is.Not.Null);
            }

            await using (var blocker = new AppDbContext(options, new CurrentCompany()))
            await using (var blockedReview = new AppDbContext(options, new CurrentCompany()))
            await using (var permissionTx = await blocker.Database.BeginTransactionAsync())
            {
                await blocker.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var pending = new TransferVoucherRepository(blockedReview, storage).ResolveAsync(voucher.PublicId, operatorName.PublicId, true, "Abono confirmado", bank.Id, new string('E', 64), 35.10m, DateTime.UtcNow);
                await Task.Delay(150);
                Assert.That(pending.IsCompleted, Is.False);
                await blocker.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, false));
                await permissionTx.CommitAsync();
                Assert.That(await pending.WaitAsync(TimeSpan.FromSeconds(20)), Is.EqualTo(VoucherResolutionResult.Conflict));
            }
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.TransferVoucherId == voucher.Id), Is.Zero);
            await db.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, true));

            var rejection = await new TransferVoucherRepository(db, storage).ResolveAsync(voucher.PublicId, operatorName.PublicId, true, "Abono confirmado", otherBank.Id, new string('C', 64), 35.10m, DateTime.UtcNow);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rejection, Is.EqualTo(VoucherResolutionResult.Conflict));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.TransferVoucherId == voucher.Id), Is.Zero);
            }

            var (Items, _) = await new TransferVoucherRepository(db, storage).ListPendingAsync(1, 20);
            Assert.That(Items.Single().TransferDestination.Active, Is.False);
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());

            var results = await Task.WhenAll(new TransferVoucherRepository(first, storage).ResolveAsync(voucher.PublicId, operatorName.PublicId, true, "Abono confirmado", bank.Id, new string('B', 64), 35.10m, DateTime.UtcNow), new TransferVoucherRepository(second, storage).ResolveAsync(voucher.PublicId, operatorName.PublicId, true, "Abono confirmado", bank.Id, new string('B', 64), 35.10m, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x == VoucherResolutionResult.Resolved), Is.EqualTo(1));
                Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(x => x.TransferVoucherId == voucher.Id), Is.EqualTo(1));
                Assert.That(await db.Set<CouponRedemption>().AsNoTracking().SingleAsync(x => x.Id == redemption.Id), Has.Property(nameof(CouponRedemption.Status)).EqualTo(CouponRedemptionStatus.Applied));
                Assert.That(await db.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos cuentas no pueden reservar simultáneamente el último uso de un cupón.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Last_quota_of_coupon_reservation_one_time_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var preparation = new AppDbContext(options, new CurrentCompany());
        try
        {
            await preparation.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var testPlan = await preparation.Plans.SingleAsync(x => x.Code == "TRIAL");
            var accounts = new List<Account>();
            var users = new List<AppUser>();
            for (var i = 0; i < 2; i++)
            {
                var account = new Account { Name = $"Cuenta {i}", ContactEmail = $"prueba{i}@example.invalid", Active = true };
                var user = new AppUser { Email = $"prueba{i}@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
                preparation.UserAccounts.Add(new AccountUser { Account = account, User = user, IsOwner = true });
                preparation.Subscriptions.Add(new Subscription { Account = account, PlanId = testPlan.Id, Status = SubscriptionStatus.Test, StartDate = now.AddDays(-1), TestEnd = now.AddDays(10) });
                accounts.Add(account);
                users.Add(user);
            }

            preparation.Set<PromoCoupon>().Add(new PromoCoupon { Code = "ULTIMO", Percentage = 10, ValidFrom = now.AddMinutes(-1), ValidUntil = now.AddHours(1), DurationMonths = 1, MaxUses = 1 });
            await preparation.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            CouponReservationRequest Request(int i) => new(accounts[i].Id, users[i].PublicId, "BASIC", BillingCycle.Monthly, "ULTIMO", 39, 3.90m, Guid.NewGuid(), now.AddMinutes(30));

            var results = await Task.WhenAll(new CouponRepository(first).ReserveOrderAsync(Request(0)), new CouponRepository(second).ReserveOrderAsync(Request(1))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x is not null), Is.EqualTo(1));
                Assert.That(await preparation.Set<CouponRedemption>().CountAsync(x => x.Status == CouponRedemptionStatus.Reserved), Is.EqualTo(1));
                Assert.That(await preparation.Set<SubscriptionOrder>().CountAsync(), Is.EqualTo(1));
                Assert.That(await preparation.Set<PaymentAttempt>().CountAsync(), Is.Zero);
            }

            var redemption = await preparation.Set<CouponRedemption>().AsNoTracking().SingleAsync();
            var holder = users[accounts.FindIndex(x => x.Id == redemption.AccountId)];
            var attempt = new PaymentAttempt { SubscriptionOrderId = redemption.OrderId, Status = PaymentAttemptStatus.Preparing, ExpiresAt = redemption.ReservationExpiresAt.Value, AcceptedBy = holder.PublicId, AcceptedAt = DateTime.UtcNow };
            Assert.That(await new PaymentAttemptRepository(preparation).ReserveAsync(redemption.AccountId, attempt), Is.EqualTo(PaymentReservationResult.Created));
            var order = await preparation.Set<SubscriptionOrder>().AsNoTracking().SingleAsync(x => x.Id == redemption.OrderId);
            var payment = new VerifiedPayment { PaymentAttemptId = attempt.Id, ProviderReference = "ord_test_cupon", Amount = order.Amount, Currency = "PEN", VerifiedAt = DateTime.UtcNow };
            preparation.Set<VerifiedPayment>().Add(payment);
            await preparation.SaveChangesAsync();
            await using var aApplication = new AppDbContext(options, new CurrentCompany());
            await using var bApplication = new AppDbContext(options, new CurrentCompany());

            var periods = await Task.WhenAll(new PaymentApplicationRepository(aApplication).ApplyFromTestAsync(redemption.AccountId, payment.Id, DateTime.UtcNow), new PaymentApplicationRepository(bApplication).ApplyFromTestAsync(redemption.AccountId, payment.Id, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periods[0], Is.Not.Null);
                Assert.That(periods[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(periods[0].Id, Is.EqualTo(periods[1].Id));
                Assert.That(await preparation.Set<SubscriptionPeriod>().CountAsync(x => x.VerifiedPaymentId == payment.Id), Is.EqualTo(1));
                Assert.That(await preparation.Set<CouponRedemption>().AsNoTracking().SingleAsync(x => x.Id == redemption.Id), Has.Property(nameof(CouponRedemption.Status)).EqualTo(CouponRedemptionStatus.Applied));
                Assert.That(await preparation.Audits.CountAsync(x => x.Action == "subscription.coupon.apply"), Is.EqualTo(1));
            }
        }
        finally
        {
            await preparation.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos ediciones con la misma versión no sobrescriben los beneficios entre sí.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Benefits_concurrent_accept_one_single_version_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var preparation = new AppDbContext(options, new CurrentCompany());
        try
        {
            await preparation.Database.MigrateAsync();
            var operatorName = new AppUser { Email = "planes@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            preparation.Set<PlatformUserPermission>().Add(new PlatformUserPermission { User = operatorName, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure });
            await preparation.SaveChangesAsync();
            var version = (await preparation.Plans.AsNoTracking().SingleAsync(x => x.Code == "BASIC")).ModifiedAt;
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var a = new PlanBenefitChanges(version, ["Beneficio A"]);
            var b = new PlanBenefitChanges(version, ["Beneficio B"]);
            AuditLog Audit() => new() { UserId = operatorName.Id, Action = "platform.plans.benefits", Entity = nameof(SubscriptionPlan), EntityId = "BASIC", Date = DateTime.UtcNow };

            await preparation.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, false));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new CommercialPlanRepository(first).UpdateBenefitsAsync("BASIC", a, Audit()), Is.False);
                Assert.That(await preparation.Audits.CountAsync(x => x.Action == "platform.plans.benefits"), Is.Zero);
            }
            await preparation.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, true));

            var results = await Task.WhenAll(new CommercialPlanRepository(first).UpdateBenefitsAsync("BASIC", a, Audit()), new CommercialPlanRepository(second).UpdateBenefitsAsync("BASIC", b, Audit())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x), Is.EqualTo(1));
                Assert.That(await preparation.Audits.CountAsync(x => x.Action == "platform.plans.benefits"), Is.EqualTo(1));
            }
            var benefits = await preparation.Set<PlanBenefit>().Where(x => x.Plan.Code == "BASIC").Select(x => x.Text).ToListAsync();
            Assert.That(benefits, Has.Count.EqualTo(1));
            Assert.That(benefits.Single(), Is.AnyOf("Beneficio A", "Beneficio B"));
        }
        finally
        {
            await preparation.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>La aplicación concurrente de un pago confirmado solo programa un período.</summary>
    [TestCase(0)]
    [TestCase(10)]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Payment_of_change_concurrent_applies_one_single_time_in_sql(int discountPercentage)
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var preparation = new AppDbContext(options, new CurrentCompany());
        try
        {
            await preparation.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
            var user = new AppUser { Email = "prueba@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            preparation.UserAccounts.Add(new AccountUser { Account = account, User = user, IsOwner = true });
            var sourcePlan = await preparation.Plans.SingleAsync(x => x.Code == "BASIC");
            var destinationPlan = await preparation.Plans.SingleAsync(x => x.Code == "PRO");
            var sourceOrder = new SubscriptionOrder { Account = account, PlanId = sourcePlan.Id, PlanCode = sourcePlan.Code, PlanName = sourcePlan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = sourcePlan.MonthlyPrice, IdempotencyKey = Guid.NewGuid() };
            var voucher = new TransferVoucher { TransferDestination = new TransferDestination { FinancialInstitution = new FinancialInstitution { Code = $"B-{Guid.NewGuid():N}", Name = $"Banco {Guid.NewGuid():N}" }, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" }, Account = account, Order = sourceOrder, Path = "prueba", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = user.PublicId, ReviewPending = false, Approved = true };
            var start = now.AddDays(-10);
            var end = now.AddDays(20);
            var subscription = new Subscription { Account = account, PlanId = sourcePlan.Id, Status = SubscriptionStatus.Active, StartDate = start, EndDate = end };
            var source = new SubscriptionPeriod { Account = account, Subscription = subscription, TransferVoucher = voucher, PlanCode = sourcePlan.Code, PlanName = sourcePlan.Name, Cycle = BillingCycle.Monthly, Amount = sourcePlan.MonthlyPrice, Currency = "PEN", Start = start, End = end };
            preparation.Set<SubscriptionPeriod>().Add(source);
            await preparation.SaveChangesAsync();
            var discount = decimal.Round(destinationPlan.AnnualPrice * discountPercentage / 100m, 2, MidpointRounding.AwayFromZero);
            var amount = destinationPlan.AnnualPrice - discount;
            var change = new SubscriptionOrder { AccountId = account.Id, PlanId = destinationPlan.Id, PlanCode = destinationPlan.Code, PlanName = destinationPlan.Name, Cycle = BillingCycle.Annual.ToString(), Amount = amount, IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = true, ProposedStart = end, ProposedEnd = end.AddYears(1), ProposedCredit = 0, ProposedCost = destinationPlan.AnnualPrice, PromoDiscount = discount, ProposedPeriodPrice = destinationPlan.AnnualPrice, QuoteExpiresAt = now.AddMinutes(5), ChangeAcceptedAt = now, ChangeAcceptedBy = user.PublicId };
            var attempt = new PaymentAttempt { Order = change, AcceptedBy = user.PublicId, AcceptedAt = now, ExpiresAt = now.AddMinutes(5) };
            var payment = new VerifiedPayment { PaymentAttempt = attempt, ProviderReference = "ord_test_ficticia", Amount = amount, Currency = "PEN", VerifiedAt = now };
            preparation.Set<VerifiedPayment>().Add(payment);
            await preparation.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());

            var results = await Task.WhenAll(new PaymentApplicationRepository(first).ApplyChangeAsync(account.Id, payment.Id, DateTime.UtcNow), new PaymentApplicationRepository(second).ApplyChangeAsync(account.Id, payment.Id, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0], Is.Not.Null);
                Assert.That(results[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0].Id, Is.EqualTo(results[1].Id));
                Assert.That(results[0].ValueForCredit, Is.EqualTo(amount));
                Assert.That(results[0].CycleReferencePrice, Is.EqualTo(destinationPlan.AnnualPrice));
                Assert.That(await preparation.Set<SubscriptionPeriod>().CountAsync(x => x.VerifiedPaymentId == payment.Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await preparation.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos solicitudes de cambio sin cobro crean una sola transición y una sola auditoría.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Change_without_charge_concurrent_is_idempotent_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var preparation = new AppDbContext(options, new CurrentCompany());
        try
        {
            await preparation.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var account = new Account { Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
            var user = new AppUser { Email = "prueba@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            preparation.UserAccounts.Add(new AccountUser { Account = account, User = user, IsOwner = true });
            var sourcePlan = await preparation.Plans.SingleAsync(x => x.Code == "BASIC");
            var destinationPlan = await preparation.Plans.SingleAsync(x => x.Code == "PRO");
            var sourceOrder = new SubscriptionOrder { Account = account, PlanId = sourcePlan.Id, PlanCode = sourcePlan.Code, PlanName = sourcePlan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = sourcePlan.MonthlyPrice, IdempotencyKey = Guid.NewGuid() };
            var voucher = new TransferVoucher { TransferDestination = new TransferDestination { FinancialInstitution = new FinancialInstitution { Code = $"B-{Guid.NewGuid():N}", Name = $"Banco {Guid.NewGuid():N}" }, Entity = "Banco de prueba", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" }, Account = account, Order = sourceOrder, Path = "prueba", HashSha256 = new string('A', 64), ContentType = "image/png", Size = 8, SentBy = user.PublicId, ReviewPending = false, Approved = true };
            var start = now.AddDays(-30);
            var end = now.AddSeconds(45);
            var subscription = new Subscription { Account = account, PlanId = sourcePlan.Id, Status = SubscriptionStatus.Active, StartDate = start, EndDate = end };
            var source = new SubscriptionPeriod { Account = account, Subscription = subscription, TransferVoucher = voucher, PlanCode = sourcePlan.Code, PlanName = sourcePlan.Name, Cycle = BillingCycle.Monthly, Amount = sourcePlan.MonthlyPrice, Currency = "PEN", MaxCompanies = sourcePlan.MaxCompanies, MaxUsers = sourcePlan.MaxUsers, MaxMonthlyDocuments = sourcePlan.MaxMonthlyDocuments, AllowsApi = sourcePlan.AllowsApi, Start = start, End = end };
            preparation.Set<SubscriptionPeriod>().Add(source);
            await preparation.SaveChangesAsync();
            var change = new SubscriptionOrder { AccountId = account.Id, PlanId = destinationPlan.Id, PlanCode = destinationPlan.Code, PlanName = destinationPlan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = 0, IdempotencyKey = Guid.NewGuid(), SourcePeriodId = source.Id, ChangeOnFinish = false, ProposedStart = now, ProposedEnd = end, ProposedCredit = 0, ProposedCost = 0, ProposedPeriodPrice = destinationPlan.MonthlyPrice, QuoteExpiresAt = end, ChangeAcceptedAt = now, ChangeAcceptedBy = user.PublicId, MaxCompanies = destinationPlan.MaxCompanies, MaxUsers = destinationPlan.MaxUsers, MaxMonthlyDocuments = destinationPlan.MaxMonthlyDocuments, AllowsApi = destinationPlan.AllowsApi };
            preparation.Set<SubscriptionOrder>().Add(change);
            await preparation.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());

            var results = await Task.WhenAll(new PaymentApplicationRepository(first).ApplyChangeWithoutChargeAsync(account.Id, change.PublicId, user.PublicId, DateTime.UtcNow), new PaymentApplicationRepository(second).ApplyChangeWithoutChargeAsync(account.Id, change.PublicId, user.PublicId, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0], Is.Not.Null);
                Assert.That(results[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results[0].Id, Is.EqualTo(results[1].Id));
                Assert.That(await preparation.Set<SubscriptionPeriod>().CountAsync(x => x.ChangeOrderWithoutChargeId == change.Id), Is.EqualTo(1));
                Assert.That(await preparation.Audits.CountAsync(x => x.Action == "subscription.change.without-charge"), Is.EqualTo(1));
                Assert.That(await preparation.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            }
        }
        finally
        {
            await preparation.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Dos operaciones sobre una cuenta se ejecutan secuencialmente.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Lock_serializes_operations_of_the_same_account()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var preparation = new AppDbContext(options, new CurrentCompany());
        try
        {
            await preparation.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta de prueba", ContactEmail = "prueba@example.invalid", Active = true };
            preparation.Accounts.Add(account);
            await preparation.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var operation1 = new CompanyRepository(first).RunWithAccountLockAsync(account.Id, async () =>
            {
                var existingItems = await first.Companies.CountAsync(x => x.AccountId == account.Id);
                if (existingItems != 0)
                {
                    return false;
                }

                first.Companies.Add(new Company { AccountId = account.Id, Ruc = "20131312955", LegalName = "Empresa de prueba", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101" });
                await first.SaveChangesAsync();
                start.SetResult();
                await release.Task.WaitAsync(TimeSpan.FromSeconds(15));
                return true;
            });
            await start.Task.WaitAsync(TimeSpan.FromSeconds(15));
            async Task<bool> QueryWithIssuanceLockAsync()
            {
                var repository = new DocumentRepository(second);
                await using var transaction = await repository.StartTransactionAsync();
                await repository.BlockAccountAsync(account.Id);
                secondEntered.TrySetResult();
                var available = await second.Companies.CountAsync(x => x.AccountId == account.Id) == 0;
                await transaction.ConfirmAsync();

                return available;
            }

            var operation2 = QueryWithIssuanceLockAsync();
            try
            {
                await Assert.ThrowsAsync<TimeoutException>(async () => await secondEntered.Task.WaitAsync(TimeSpan.FromMilliseconds(500)));
            }
            finally
            {
                release.TrySetResult();
            }

            await Task.WhenAll(operation1, operation2).WaitAsync(TimeSpan.FromSeconds(15));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondEntered.Task.IsCompletedSuccessfully, Is.True);
                Assert.That(operation1.Result, Is.True);
                Assert.That(operation2.Result, Is.False);
            }
        }
        finally
        {
            await preparation.Database.EnsureDeletedAsync();
        }
    }
}