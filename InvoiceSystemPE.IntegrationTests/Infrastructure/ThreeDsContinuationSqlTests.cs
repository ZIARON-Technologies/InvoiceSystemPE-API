using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica la autorización y la toma concurrente de la continuación 3DS en SQL Server.</summary>
[TestFixture]
public sealed class ThreeDsContinuationSqlTests
{
    private sealed class ControlledClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }

    /// <summary>La titularidad y el vencimiento se comprueban después de esperar el bloqueo de cuenta.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Continuation_revalidates_holder_and_expiration_low_lock()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var now = DateTimeOffset.UtcNow;
            var clock = new ControlledClock(now);
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            var holder = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            var company = new Company { Account = account, Ruc = "20131312955", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Active = true };
            var order = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = "Monthly", Amount = plan.MonthlyPrice, IdempotencyKey = Guid.NewGuid() };
            var fingerprint = new string('A', 64);
            var attempt = new PaymentAttempt { Order = order, AcceptedBy = holder.PublicId, ExpiresAt = now.UtcDateTime.AddMinutes(1), Method = PaymentAttemptMethod.TokenizedCharge, Status = PaymentAttemptStatus.RequiresAuthentication, AuthenticationFingerprint = fingerprint };
            db.AddRange(company, new AccountUser { Account = account, User = holder, IsOwner = true }, attempt);
            await db.SaveChangesAsync();

            await using (var verification = new AppDbContext(options, new CurrentCompany()))
            {
                var repository = new PaymentAttemptRepository(verification, clock);
                Assert.That(await repository.TakeAuthenticationContinuationAsync(account.Id, company.Id, Guid.NewGuid(), attempt.Id, fingerprint), Is.False);
                await db.Users.Where(x => x.Id == holder.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, false));
                Assert.That(await repository.TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint), Is.False);
                await db.Users.Where(x => x.Id == holder.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, true));
                await db.Companies.IgnoreQueryFilters().Where(x => x.Id == company.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, false));
                Assert.That(await repository.TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint), Is.False);
                await db.Companies.IgnoreQueryFilters().Where(x => x.Id == company.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, true));
                await db.Accounts.Where(x => x.Id == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Active, false));
                Assert.That(await repository.TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint), Is.False);
                await db.Accounts.Where(x => x.Id == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Active, true));
            }
            await using (var lockItem = new AppDbContext(options, new CurrentCompany()))
            await using (var operation = new AppDbContext(options, new CurrentCompany()))
            await using (var transaction = await lockItem.Database.BeginTransactionAsync())
            {
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var pending = new PaymentAttemptRepository(operation, clock).TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint);
                await Task.Delay(150);
                Assert.That(pending.IsCompleted, Is.False);
                await lockItem.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, false));
                await transaction.CommitAsync();
                Assert.That(await pending.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            await db.UserAccounts.Where(x => x.AccountId == account.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.IsOwner, true));
            await using (var lockItem = new AppDbContext(options, new CurrentCompany()))
            await using (var operation = new AppDbContext(options, new CurrentCompany()))
            await using (var transaction = await lockItem.Database.BeginTransactionAsync())
            {
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {account.Id}").SingleAsync();
                var pending = new PaymentAttemptRepository(operation, clock).TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint);
                await Task.Delay(150);
                Assert.That(pending.IsCompleted, Is.False);
                clock.Now = now.AddMinutes(2);
                await transaction.CommitAsync();
                Assert.That(await pending.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            clock.Now = now;
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var results = await Task.WhenAll(
                new PaymentAttemptRepository(first, clock).TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint),
                new PaymentAttemptRepository(second, clock).TakeAuthenticationContinuationAsync(account.Id, company.Id, holder.PublicId, attempt.Id, fingerprint)).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(results.Count(x => x), Is.EqualTo(1));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}