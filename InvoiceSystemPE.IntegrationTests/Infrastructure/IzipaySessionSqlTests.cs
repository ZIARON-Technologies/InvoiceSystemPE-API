using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica restricciones de correlación de sesiones de Izipay en SQL Server.</summary>
[TestFixture]
public sealed class IzipaySessionSqlTests
{
    /// <summary>Una transacción, orden externa e intento no pueden asociarse a más de una sesión.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Correlation_is_unique_and_not_stores_token()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            SubscriptionOrder Order() => new() { Account = account, PlanId = plan.Id, PlanCode = plan.Code, PlanName = plan.Name, Cycle = "Mensual", Amount = 39, IdempotencyKey = Guid.NewGuid() };
            var first = new PaymentAttempt { Order = Order(), Method = PaymentAttemptMethod.Izipay, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            var second = new PaymentAttempt { Order = Order(), Method = PaymentAttemptMethod.Izipay, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            db.AddRange(first, second);
            await db.SaveChangesAsync();
            db.Set<IzipaySession>().Add(new IzipaySession { PaymentAttemptId = first.Id, Transaction = "transaccion1", OrderNumber = "orden1", ExpiresAt = DateTime.UtcNow.AddMinutes(10) });
            await db.SaveChangesAsync();
            foreach (var duplicate in new[]
            {
                new IzipaySession { PaymentAttemptId = second.Id, Transaction = "transaccion1", OrderNumber = "orden2", ExpiresAt = DateTime.UtcNow.AddMinutes(10) },
                new IzipaySession { PaymentAttemptId = second.Id, Transaction = "transaccion2", OrderNumber = "orden1", ExpiresAt = DateTime.UtcNow.AddMinutes(10) },
                new IzipaySession { PaymentAttemptId = first.Id, Transaction = "transaccion3", OrderNumber = "orden3", ExpiresAt = DateTime.UtcNow.AddMinutes(10) }
            })
            {
                await using var other = new AppDbContext(options, new CurrentCompany());
                other.Set<IzipaySession>().Add(duplicate);
                await Assert.ThrowsAsync<DbUpdateException>(async () => await other.SaveChangesAsync());
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await db.Set<IzipaySession>().CountAsync(), Is.EqualTo(1));
                Assert.That(typeof(IzipaySession).GetProperties().Any(x => x.Name.Contains("Token", StringComparison.OrdinalIgnoreCase)), Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>La reserva guarda intento y correlación de forma atómica y rechaza identificadores duplicados.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Reservation_saves_correlation_without_allow_transactions_duplicate()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var testPlan = await db.Plans.SingleAsync(x => x.Code == "TRIAL");
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var accounts = new List<Account>();
            var holders = new List<AppUser>();
            var orders = new List<SubscriptionOrder>();
            for (var i = 0; i < 2; i++)
            {
                var account = new Account { Name = $"Cuenta {i}", ContactEmail = $"titular{i}@example.invalid", Active = true };
                var holder = new AppUser { Email = $"titular{i}@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
                var order = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = plan.MonthlyPrice, IdempotencyKey = Guid.NewGuid() };
                db.AddRange(order, new AccountUser { Account = account, User = holder, IsOwner = true }, new Subscription { Account = account, Plan = testPlan, Status = SubscriptionStatus.Test, StartDate = DateTime.UtcNow.AddDays(-1), TestEnd = DateTime.UtcNow.AddDays(1) });
                accounts.Add(account);
                holders.Add(holder);
                orders.Add(order);
            }
            await db.SaveChangesAsync();
            PaymentAttempt New(int index, string transaction, string number)
            {
                var expires = DateTime.UtcNow.AddMinutes(10);
                return new PaymentAttempt { SubscriptionOrderId = orders[index].Id, AcceptedBy = holders[index].PublicId, AcceptedAt = DateTime.UtcNow, ExpiresAt = expires, Method = PaymentAttemptMethod.Izipay, Status = PaymentAttemptStatus.Preparing, IzipaySession = new IzipaySession { Transaction = transaction, OrderNumber = number, ExpiresAt = expires } };
            }

            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new PaymentAttemptRepository(first).ReserveAsync(accounts[0].Id, New(0, "transaccion1", "orden1")), Is.EqualTo(PaymentReservationResult.Created));
                Assert.That(await new PaymentAttemptRepository(second).ReserveAsync(accounts[1].Id, New(1, "transaccion1", "orden2")), Is.EqualTo(PaymentReservationResult.ExistsPendingOtherOrder));
                Assert.That(await db.Set<PaymentAttempt>().CountAsync(), Is.EqualTo(1));
                Assert.That(await db.Set<IzipaySession>().CountAsync(), Is.EqualTo(1));
            }
            await using var thirdParty = new AppDbContext(options, new CurrentCompany());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new PaymentAttemptRepository(thirdParty).ReserveAsync(accounts[1].Id, New(1, "transaccion2", "orden2")), Is.EqualTo(PaymentReservationResult.Created));
                Assert.That(await db.Set<IzipaySession>().CountAsync(), Is.EqualTo(2));
            }
            var firstAttempt = await db.Set<PaymentAttempt>().AsNoTracking().SingleAsync(x => x.SubscriptionOrderId == orders[0].Id);
            var secondAttempt = await db.Set<PaymentAttempt>().AsNoTracking().SingleAsync(x => x.SubscriptionOrderId == orders[1].Id);
            await using var aClosing = new AppDbContext(options, new CurrentCompany());
            await using var bClosing = new AppDbContext(options, new CurrentCompany());
            var closings = await Task.WhenAll(
                new PaymentAttemptRepository(aClosing).FinishIzipaySessionAsync(firstAttempt.Id, "transaccion1", true),
                new PaymentAttemptRepository(bClosing).FinishIzipaySessionAsync(firstAttempt.Id, "transaccion1", false)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(closings.Count(x => x), Is.EqualTo(1));
                Assert.That(await new PaymentAttemptRepository(aClosing).FinishIzipaySessionAsync(firstAttempt.Id, "transaccion1", true), Is.False);
                Assert.That(await new PaymentAttemptRepository(bClosing).FinishIzipaySessionAsync(secondAttempt.Id, "transaccion1", true), Is.False);
                Assert.That(await new PaymentAttemptRepository(bClosing).FinishIzipaySessionAsync(secondAttempt.Id, "transaccion2", false), Is.True);
            }
            var secondSaved = await db.Set<PaymentAttempt>().AsNoTracking().SingleAsync(x => x.Id == secondAttempt.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondSaved.Status, Is.EqualTo(PaymentAttemptStatus.UnknownResult));
                Assert.That(secondSaved.ProviderReference, Is.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}