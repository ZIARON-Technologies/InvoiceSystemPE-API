using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Pruebas de exclusión mutua de tarjetas en una base temporal SQL Server LocalDB.</summary>
[TestFixture]
public sealed class PaymentCardSqlTests
{
    /// <summary>Dos reservas simultáneas crean una tarjeta y permiten un solo intento de eliminación.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Reservation_and_deletion_concurrent_are_unique()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "cuenta@example.invalid", Active = true };
            db.Accounts.Add(account);
            await db.SaveChangesAsync();
            var acceptedText = "Condiciones: renovación, Perú, S/ y carácter 𐐷";
            var acceptedBytes = System.Text.Encoding.UTF8.GetBytes(acceptedText);
            var acceptedFingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(acceptedBytes));
            var idempotencyKey = Guid.NewGuid();
            var user = Guid.NewGuid();
            PaymentCard New()
            {
                return new PaymentCard { AccountId = account.Id, IdempotencyKey = idempotencyKey, Status = PaymentCardStatus.Preparing, AcceptedBy = user, AcceptedAt = DateTime.UtcNow, TermsVersion = "prueba", TermsTextUtf8 = acceptedBytes, ConditionFingerprint = acceptedFingerprint, TermsUrl = "https://ejemplo.invalid/terms" };
            }

            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var reservations = await Task.WhenAll(new PaymentCardRepository(first).ReserveAsync(New()), new PaymentCardRepository(second).ReserveAsync(New())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservations.Count(x => x.Created), Is.EqualTo(1));
                Assert.That(reservations[0].Card.Id, Is.EqualTo(reservations[1].Card.Id));
            }
            var cardId = reservations[0].Card.PublicId;
            var repo = new PaymentCardRepository(db);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await repo.SaveCustomerAsync(reservations[0].Card.Id, "client-encryption"), Is.True);
                Assert.That(await repo.ActivateAsync(reservations[0].Card.Id, "card-encryption", "Visa", "1234"), Is.True);
                Assert.That(await repo.DisableAsync(account.Id, cardId, DateTime.UtcNow), Is.True);
            }

            var deletions = await Task.WhenAll(new PaymentCardRepository(first).ReserveDeletionAsync(account.Id, cardId, DateTime.UtcNow), new PaymentCardRepository(second).ReserveDeletionAsync(account.Id, cardId, DateTime.UtcNow)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(deletions.Count(x => x), Is.EqualTo(1));
                Assert.That(await repo.ConfirmDeletionAsync(account.Id, cardId, DateTime.UtcNow), Is.True);
            }
            var result = await db.Set<PaymentCard>().AsNoTracking().SingleAsync(x => x.PublicId == cardId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(System.Text.Encoding.UTF8.GetString(result.TermsTextUtf8), Is.EqualTo(acceptedText));
                Assert.That(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(result.TermsTextUtf8)), Is.EqualTo(acceptedFingerprint));
                Assert.That(result.ProtectedCard, Is.Null);
                Assert.That(result.ConfirmedDeletionAt, Is.Not.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}