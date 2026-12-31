using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica la reserva y aislamiento de referencias de tarjetas por cuenta.</summary>
[TestFixture]
public sealed class PaymentCardRepositoryTests
{
    /// <summary>La misma clave no crea otra reserva y una cuenta no ve las tarjetas de otra.</summary>
    [Test]
    public async Task Reservation_is_idempotent_and_separates_accounts()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        context.Accounts.AddRange(new Account { Id = 1 }, new Account { Id = 2 });
        await context.SaveChangesAsync();
        var repository = new PaymentCardRepository(context);
        var idempotencyKey = Guid.NewGuid();
        var (card, created) = await repository.ReserveAsync(new PaymentCard { AccountId = 1, IdempotencyKey = idempotencyKey, Status = PaymentCardStatus.Preparing });
        var (cardRepeated, createdRepeated) = await repository.ReserveAsync(new PaymentCard { AccountId = 1, IdempotencyKey = idempotencyKey, Status = PaymentCardStatus.Preparing });
        var (_, otherCreated) = await repository.ReserveAsync(new PaymentCard { AccountId = 2, IdempotencyKey = idempotencyKey, Status = PaymentCardStatus.Preparing });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created, Is.True);
            Assert.That(createdRepeated, Is.False);
            Assert.That(cardRepeated.Id, Is.EqualTo(card.Id));
            Assert.That(otherCreated, Is.True);
            Assert.That(await repository.ListAsync(1), Has.Count.EqualTo(1));
            Assert.That(await repository.ListAsync(2), Has.Count.EqualTo(1));
        }
    }

    /// <summary>Un resultado incierto no permite activar ni sustituir la referencia pendiente.</summary>
    [Test]
    public async Task Result_unknown_not_can_activate()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        context.Accounts.Add(new Account { Id = 1 });
        await context.SaveChangesAsync();
        var repository = new PaymentCardRepository(context);
        var (card, _) = await repository.ReserveAsync(new PaymentCard { AccountId = 1, IdempotencyKey = Guid.NewGuid(), Status = PaymentCardStatus.Preparing });

        Assert.That(await repository.SaveCustomerAsync(card.Id, "protected-reference"), Is.True);
        await repository.MarkUnknownAsync(card.Id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repository.ActivateAsync(card.Id, "protected-card", "Visa", "1234"), Is.False);
            Assert.That((await repository.ListAsync(1))[0].Status, Is.EqualTo(PaymentCardStatus.UnknownResult));
        }
    }

    /// <summary>El panel muestra solo pendientes y no devuelve referencias cifradas.</summary>
    [Test]
    public async Task Panel_list_records_and_deletions_pending()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        var account = new Account { Id = 1, Name = "Cuenta" };
        context.Accounts.Add(account);
        context.AddRange(
            new PaymentCard { Account = account, Status = PaymentCardStatus.UnknownResult, ProtectedCustomer = "secret-reference" },
            new PaymentCard { Account = account, Status = PaymentCardStatus.Withdrawn, RequestedDeletionAt = DateTime.UtcNow, ProtectedCard = "other-secret-reference" },
            new PaymentCard { Account = account, Status = PaymentCardStatus.Active });
        await context.SaveChangesAsync();

        var (items, total) = await new PlatformPanelRepository(context).ListPendingCardsAsync(1, 10);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(total, Is.EqualTo(2));
            Assert.That(items.Select(x => x.Status), Does.Contain(PaymentCardStatus.UnknownResult));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Select(x => x.Status), Does.Contain(PaymentCardStatus.Withdrawn));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(items), Does.Not.Contain("secret-reference"));
        }
    }
}