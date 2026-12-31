using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica el registro de tarjetas con proveedor simulado.</summary>
[TestFixture]
public sealed class PaymentCardServiceTests
{
    /// <summary>Un reintento idempotente no llama de nuevo al proveedor ni expone sus referencias.</summary>
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public async Task Record_not_resends_token_still_if_the_result_is_uncertain(bool fail, bool failDeletion)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        var currentCompany = new CurrentCompany();
        currentCompany.Set(10);
        await using var context = new AppDbContext(options, currentCompany);
        var user = new AppUser { Id = 1, PublicId = Guid.NewGuid() };
        var account = new Account { Id = 1 };
        context.AddRange(user, account, new Company { Id = 10, AccountId = 1 }, new AccountUser { AccountId = 1, UserId = 1, IsOwner = true });
        await context.SaveChangesAsync();
        var provider = new SimulatedGateway { FailCard = fail, FailDeletion = failDeletion };
        var settings = new PaymentCardOptions { TermsVersion = "v1", TermsUrl = "https://ejemplo.invalid/terms", TermsText = "Condiciones de prueba" };
        var service = new PaymentCardService(new CompanyRepository(context), new SecurityRepository(context), new PaymentCardRepository(context), provider, new CardReferenceProtector(new EphemeralDataProtectionProvider()), settings, TimeProvider.System);
        var request = new PaymentCardRequest(Guid.NewGuid(), true, "v1", "tkn_test_ficticio", new GatewayCustomerData("Nombre", "Apellido", "correo@ejemplo.pe", "Dirección", "Lima", "PE", "999999999"), settings.ConditionFingerprint());

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.TermsAsync(10, user.PublicId)).Value.Version, Is.EqualTo("v1"));
            Assert.That((await service.TermsAsync(10, Guid.NewGuid())).Status, Is.False);
        }
        settings.TermsUrl = "http://ejemplo.invalid/terms";
        Assert.That((await service.RegisterAsync(10, user.PublicId, request)).Status, Is.False);
        settings.TermsUrl = "https://ejemplo.invalid/terms";
        var withoutPermission = await service.RegisterAsync(10, Guid.NewGuid(), request);
        var invalidTerms = await service.RegisterAsync(10, user.PublicId, request with { TermsVersion = "otra" });
        var withoutAcceptance = await service.RegisterAsync(10, user.PublicId, request with { AcceptsTerms = false });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutPermission.Status || invalidTerms.Status || withoutAcceptance.Status, Is.False);
            Assert.That(provider.Customers, Is.Zero);
        }

        settings.TermsText = "Condiciones modificadas";
        Assert.That((await service.RegisterAsync(10, user.PublicId, request)).Status, Is.False);
        settings.TermsText = "Condiciones de prueba";
        var first = await service.RegisterAsync(10, user.PublicId, request);
        var second = await service.RegisterAsync(10, user.PublicId, request);
        var record = await context.Set<PaymentCard>().AsNoTracking().SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status && second.Status, Is.True);
            Assert.That(first.Value.Status, Is.EqualTo(fail ? PaymentCardStatus.UnknownResult : PaymentCardStatus.Active));
            Assert.That(second.Value.Id, Is.EqualTo(first.Value.Id));
            Assert.That(provider.Customers, Is.EqualTo(1));
            Assert.That(provider.Cards, Is.EqualTo(1));
            Assert.That(record.ProtectedCustomer, Does.Not.Contain("cus_test_ficticio"));
            Assert.That(System.Text.Encoding.UTF8.GetString(record.TermsTextUtf8), Is.EqualTo(settings.TermsText));
            Assert.That(record.ConditionFingerprint, Is.EqualTo(settings.ConditionFingerprint()));
            Assert.That(record.TermsUrl, Is.EqualTo(settings.TermsUrl));
        }
        var evidence = await service.AcceptanceAsync(10, user.PublicId, record.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(evidence.Value.Text, Is.EqualTo(settings.TermsText));
            Assert.That((await service.AcceptanceAsync(10, Guid.NewGuid(), record.PublicId)).Status, Is.False);
        }
        var persistedCard = await context.Set<PaymentCard>().SingleAsync();
        var originalText = persistedCard.TermsTextUtf8;
        persistedCard.TermsTextUtf8 = System.Text.Encoding.UTF8.GetBytes("Texto alterado");
        await context.SaveChangesAsync();
        Assert.That((await service.AcceptanceAsync(10, user.PublicId, record.PublicId)).Status, Is.False);
        persistedCard.TermsTextUtf8 = originalText;
        await context.SaveChangesAsync();
        if (!fail)
        {
            Assert.That(record.ProtectedCard, Does.Not.Contain("crd_test_ficticia"));
            var foreign = await service.DisableAsync(10, Guid.NewGuid(), first.Value.Id);
            Assert.That(foreign.Status, Is.False);
            var disabled = await service.DisableAsync(10, user.PublicId, first.Value.Id);
            var repeated = await service.DisableAsync(10, user.PublicId, first.Value.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(disabled.Value.Status, Is.EqualTo(PaymentCardStatus.Withdrawn));
                Assert.That(repeated.Value.Status, Is.EqualTo(PaymentCardStatus.Withdrawn));
                Assert.That((await context.Set<PaymentCard>().AsNoTracking().SingleAsync()).WithdrawnAt, Is.Not.Null);
            }
            var foreignDeleted = await service.DeleteInProviderAsync(10, Guid.NewGuid(), first.Value.Id);
            Assert.That(foreignDeleted.Status, Is.False);
            var deleted = await service.DeleteInProviderAsync(10, user.PublicId, first.Value.Id);
            var repetition = await service.DeleteInProviderAsync(10, user.PublicId, first.Value.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted.Status, Is.EqualTo(!failDeletion));
                Assert.That(repetition.Status, Is.EqualTo(!failDeletion));
                Assert.That(provider.Deletions, Is.EqualTo(1));
            }
            var final = await context.Set<PaymentCard>().AsNoTracking().SingleAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(final.RequestedDeletionAt, Is.Not.Null);
                Assert.That(final.ConfirmedDeletionAt.HasValue, Is.EqualTo(!failDeletion));
                Assert.That(final.ProtectedCard is null, Is.EqualTo(!failDeletion));
            }
        }
    }

    /// <summary>La conciliación solo acepta una tarjeta del mismo cliente y guarda una auditoría sin secretos.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reconciliation_valid_customer_in_provider(bool customerMatches)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        var account = new Account { Id = 1 };
        var operatorName = new AppUser { Id = 2, PublicId = Guid.NewGuid(), Active = true, MfaEnabled = true };
        var card = new PaymentCard { Account = account, Status = PaymentCardStatus.UnknownResult, IdempotencyKey = Guid.NewGuid(), TermsVersion = "v1" };
        var protector = new CardReferenceProtector(new EphemeralDataProtectionProvider());
        card.ProtectedCustomer = protector.Protect(1, card.PublicId, true, "cus_test_ficticio");
        context.AddRange(account, operatorName, card);
        await context.SaveChangesAsync();
        var audit = new SimulatedAudit();
        var provider = new SimulatedGateway { QueriedCustomer = customerMatches ? "cus_test_ficticio" : "cus_test_ajeno" };
        var service = new CardReconciliationService(new UserRepository(context), new PaymentCardRepository(context), audit, provider, protector, TimeProvider.System);
        var result = await service.ReconcileRecordAsync(operatorName.PublicId, card.PublicId, new CardReconciliationRequest("crd_test_ficticia", "Consulta operativa"));

        Assert.That(result.Status, Is.EqualTo(customerMatches));
        var saved = await context.Set<PaymentCard>().AsNoTracking().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.Status, Is.EqualTo(customerMatches ? PaymentCardStatus.Active : PaymentCardStatus.UnknownResult));
            Assert.That(audit.Records, Has.Count.EqualTo(1));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(audit.Records), Does.Not.Contain("crd_test_ficticia").And.Not.Contain("cus_test_ficticio"));
            Assert.That(await context.Audits.CountAsync(x => x.Action == "platform.cards.reconcile-record"), Is.EqualTo(customerMatches ? 1 : 0));
        }
    }

    /// <summary>Una tarjeta inactiva no se considera eliminada y un cliente diferente no se acepta.</summary>
    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public async Task Query_of_deletion_not_confirms_the_deleted(bool active, bool customerMatches)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        var account = new Account { Id = 1 };
        var operatorName = new AppUser { Id = 2, PublicId = Guid.NewGuid(), Active = true, MfaEnabled = true };
        var card = new PaymentCard { Account = account, Status = PaymentCardStatus.Withdrawn, RequestedDeletionAt = DateTime.UtcNow, IdempotencyKey = Guid.NewGuid(), TermsVersion = "v1" };
        var protector = new CardReferenceProtector(new EphemeralDataProtectionProvider());
        card.ProtectedCustomer = protector.Protect(1, card.PublicId, true, "cus_test_ficticio");
        card.ProtectedCard = protector.Protect(1, card.PublicId, false, "crd_test_ficticia");
        context.AddRange(account, operatorName, card);
        await context.SaveChangesAsync();
        var audit = new SimulatedAudit();
        var provider = new SimulatedGateway { QueriedCustomer = customerMatches ? "cus_test_ficticio" : "cus_test_ajeno", ActiveCard = active };
        var service = new CardReconciliationService(new UserRepository(context), new PaymentCardRepository(context), audit, provider, protector, TimeProvider.System);
        var result = await service.QueryDeletionAsync(operatorName.PublicId, card.PublicId, "Revisión operativa");

        Assert.That(result.Status, Is.EqualTo(customerMatches));
        if (customerMatches)
        {
            Assert.That(result.Value.ActiveInProvider, Is.EqualTo(active));
        }

        var saved = await context.Set<PaymentCard>().AsNoTracking().SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(saved.ConfirmedDeletionAt, Is.Null);
            Assert.That(saved.ProtectedCard, Is.Not.Null);
            Assert.That(audit.Records, Has.Count.EqualTo(1));
            Assert.That(System.Text.Json.JsonSerializer.Serialize(audit.Records), Does.Not.Contain("crd_test_ficticia"));
        }
    }

    private sealed class SimulatedAudit : IAuditLog
    {
        public List<AuditLog> Records { get; } = [];

        public Task RegisterAsync(AuditLog audit, CancellationToken cancellationToken = default)
        {
            Records.Add(audit);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditLog>> RecentAsync(int userId, string prefix, int top, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> ExistsAsync(int companyId, string action, DateTime from, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class SimulatedGateway : ICardGateway
    {
        public bool FailCard { get; set; }
        public bool FailDeletion { get; set; }
        public int Customers { get; private set; }
        public int Cards { get; private set; }
        public int Deletions { get; private set; }
        public string QueriedCustomer { get; set; } = "cus_test_ficticio";
        public bool ActiveCard { get; set; } = true;

        public bool Available()
        {
            return true;
        }

        public Task<string> CreateCustomerAsync(GatewayCustomerData data, CancellationToken cancellationToken = default)
        {
            Customers++;
            return Task.FromResult("cus_test_ficticio");
        }

        public Task<GatewayCard> CreateCardAsync(string customerId, string temporaryToken, CancellationToken cancellationToken = default)
        {
            Cards++;
            if (FailCard)
            {
                throw new HttpRequestException();
            }

            return Task.FromResult(new GatewayCard("crd_test_ficticia", customerId, "Visa", "1234"));
        }

        public Task DeleteCardAsync(string cardId, CancellationToken cancellationToken = default)
        {
            Deletions++;
            if (FailDeletion)
            {
                throw new HttpRequestException();
            }

            return Task.CompletedTask;
        }

        public Task<GatewayCard> QueryCardAsync(string cardId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new GatewayCard(cardId, QueriedCustomer, "Visa", "1234", ActiveCard));
        }
    }
}