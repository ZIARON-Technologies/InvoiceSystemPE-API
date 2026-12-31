using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Prueba la exclusión mutua de autorizaciones en SQL Server LocalDB temporal.</summary>
[TestFixture]
public sealed class RenewalAuthorizationSqlTests
{
    /// <summary>Solo se permite una autorización y se coordina la revocación con la deshabilitación de la tarjeta.</summary>
    [TestCase(false)]
    [TestCase(true)]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Authorization_and_revocation_respect_the_lock_of_account(bool custom)
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var renewalSettings = new InvoiceSystemPE.Domain.Models.PaymentCardOptions { RenewalTermsVersion = "prueba", RenewalTermsUrl = "https://ejemplo.invalid/terms", RenewalTermsText = "Condiciones de prueba" };
            var termsText = System.Text.Encoding.UTF8.GetBytes(renewalSettings.RenewalTermsText);
            var now = DateTime.UtcNow;
            var plan = await db.Plans.SingleAsync(x => x.Code == "BASIC");
            var account = new Account { Name = "Cuenta temporal", ContactEmail = "titular@example.invalid", Active = true };
            var user = new AppUser { Email = "titular@example.invalid", Names = "Titular", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            db.UserAccounts.Add(new AccountUser { Account = account, User = user, IsOwner = true });
            var card = new PaymentCard { Account = account, IdempotencyKey = Guid.NewGuid(), AcceptedBy = user.PublicId, AcceptedAt = now, TermsVersion = "prueba", Status = PaymentCardStatus.Active, ProtectedCustomer = "client-encryption", ProtectedCard = "card-encryption", Brand = "Visa", LastFour = "1234" };
            var subscription = new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = now.AddDays(-1), EndDate = now.AddDays(29) };
            var order = new SubscriptionOrder { Account = account, Plan = plan, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly.ToString(), Amount = 0, IdempotencyKey = Guid.NewGuid() };
            var period = new SubscriptionPeriod { Account = account, Subscription = subscription, ChangeOrderWithoutCharge = order, PlanCode = plan.Code, PlanName = plan.Name, Cycle = BillingCycle.Monthly, Amount = 0, Currency = "PEN", Start = now.AddDays(-1), End = now.AddDays(29), MaxCompanies = plan.MaxCompanies, MaxUsers = plan.MaxUsers, MaxMonthlyDocuments = plan.MaxMonthlyDocuments, AllowsApi = plan.AllowsApi };
            var price = custom ? 140 : plan.MonthlyPrice;
            if (custom)
            {
                var request = new CustomPlanRequest { Account = account, IdempotencyKey = Guid.NewGuid(), RequestedBy = user.PublicId, Companies = 5, Users = 3, MonthlyDocuments = 1000 };
                period.CustomProposal = new CustomPlanProposal { Request = request, BasePlan = plan, BasePlanCode = plan.Code, BasePlanName = plan.Name, Price = 100, RenewalPrice = price, Currency = "PEN", Cycle = period.Cycle, MaxCompanies = 5, MaxUsers = 3, MaxDocuments = 1000, AllowsApi = true, Terms = "Condiciones de prueba", ExpiresAt = now.AddDays(1), CreatedAt = now.AddDays(-1), CreatedBy = Guid.NewGuid(), Version = 1, AcceptedBy = user.PublicId, AcceptedAt = now.AddMinutes(-1) };
                period.MaxCompanies = 5;
                period.MaxUsers = 3;
                period.MaxMonthlyDocuments = 1000;
                period.AllowsApi = true;
            }
            db.AddRange(card, period);
            await db.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());

            var authorizations = await Task.WhenAll(new RenewalAuthorizationRepository(first).RegisterAsync(account.Id, card.PublicId, user.PublicId, plan.Code, BillingCycle.Monthly.ToString(), price, "PEN", "prueba", now, termsText, renewalSettings.RenewalConditionFingerprint(), renewalSettings.RenewalTermsUrl), new RenewalAuthorizationRepository(second).RegisterAsync(account.Id, card.PublicId, user.PublicId, plan.Code, BillingCycle.Monthly.ToString(), price, "PEN", "prueba", now, termsText, renewalSettings.RenewalConditionFingerprint(), renewalSettings.RenewalTermsUrl)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(authorizations.Count(x => x is not null), Is.EqualTo(1));
                Assert.That(await db.Set<RenewalAuthorization>().CountAsync(x => x.AccountId == account.Id && x.RevokedAt == null), Is.EqualTo(1));
            }
            var authorization = authorizations.Single(x => x is not null);
            await using var aReservation = new AppDbContext(options, new CurrentCompany());
            await using var bReservation = new AppDbContext(options, new CurrentCompany());
            var reservations = await Task.WhenAll(new RenewalReservationRepository(aReservation, renewalSettings).ReserveAsync(authorization.PublicId, "prueba", now, TimeSpan.FromDays(30)), new RenewalReservationRepository(bReservation, renewalSettings).ReserveAsync(authorization.PublicId, "prueba", now, TimeSpan.FromDays(30))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservations[0], Is.Not.Null);
                Assert.That(reservations[1], Is.Not.Null);
            }
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reservations[0].Id, Is.EqualTo(reservations[1].Id));
                Assert.That(await db.Set<RenewalReservation>().CountAsync(x => x.SourcePeriodId == period.Id), Is.EqualTo(1));
            }
            await using var aAttempt = new AppDbContext(options, new CurrentCompany());
            await using var bAttempt = new AppDbContext(options, new CurrentCompany());
            var attempts = await Task.WhenAll(new RenewalReservationRepository(aAttempt, renewalSettings).PrepareAttemptAsync(reservations[0].PublicId, "prueba", now), new RenewalReservationRepository(bAttempt, renewalSettings).PrepareAttemptAsync(reservations[0].PublicId, "prueba", now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(attempts.Count(x => x.Created), Is.EqualTo(1));
                Assert.That(attempts[0].Attempt.Id, Is.EqualTo(attempts[1].Attempt.Id));
            }
            await using var query = new AppDbContext(options, new CurrentCompany());
            var candidates = await new RenewalReservationRepository(query, renewalSettings).ListCandidatesAsync(0, 10, "prueba", now, TimeSpan.FromDays(30));
            Assert.That(candidates.Select(x => x.AuthorizationId), Does.Contain(authorization.PublicId));
            await using var aSubmission = new AppDbContext(options, new CurrentCompany());
            await using var bSubmission = new AppDbContext(options, new CurrentCompany());
            var submissions = await Task.WhenAll(new RenewalReservationRepository(aSubmission, renewalSettings).TakeForSubmissionAsync(reservations[0].PublicId, "prueba", now), new RenewalReservationRepository(bSubmission, renewalSettings).TakeForSubmissionAsync(reservations[0].PublicId, "prueba", now)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(submissions.Count(x => x is not null), Is.EqualTo(1));
                Assert.That((await new RenewalReservationRepository(query, renewalSettings).ListCandidatesAsync(0, 10, "prueba", now, TimeSpan.FromDays(30))), Is.Empty);
            }

            await using var thirdParty = new AppDbContext(options, new CurrentCompany());
            await using var fourth = new AppDbContext(options, new CurrentCompany());
            var revoke = new RenewalAuthorizationRepository(thirdParty).RevokeAsync(account.Id, user.PublicId, now);
            var deactivate = new PaymentCardRepository(fourth).DisableAsync(account.Id, card.PublicId, now);
            await Task.WhenAll((Task)revoke, deactivate).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await revoke).Revoked, Is.True);
                Assert.That((await revoke).PendingCharge, Is.True);
                Assert.That(await db.Set<RenewalAuthorization>().CountAsync(x => x.AccountId == account.Id && x.RevokedAt == null), Is.Zero);
                Assert.That(await db.Audits.CountAsync(x => x.AccountId == account.Id && x.Action == "subscription.renewal.authorize"), Is.EqualTo(1));
                Assert.That(await db.Audits.CountAsync(x => x.AccountId == account.Id && x.Action == "subscription.renewal.revoke"), Is.EqualTo(1));
            }

            var secondCard = new PaymentCard { AccountId = account.Id, IdempotencyKey = Guid.NewGuid(), AcceptedBy = user.PublicId, AcceptedAt = now, TermsVersion = "prueba", Status = PaymentCardStatus.Active, ProtectedCustomer = "client-encryption", ProtectedCard = "card-encryption", Brand = "Visa", LastFour = "1234" };
            db.Add(secondCard);
            await db.SaveChangesAsync();
            await using var fifth = new AppDbContext(options, new CurrentCompany());
            await using var sixth = new AppDbContext(options, new CurrentCompany());
            var authorize = new RenewalAuthorizationRepository(fifth).RegisterAsync(account.Id, secondCard.PublicId, user.PublicId, plan.Code, BillingCycle.Monthly.ToString(), price, "PEN", "prueba", now, termsText, renewalSettings.RenewalConditionFingerprint(), renewalSettings.RenewalTermsUrl);
            var disable = new PaymentCardRepository(sixth).DisableAsync(account.Id, secondCard.PublicId, now);
            await Task.WhenAll(authorize, disable).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That((await authorize) is not null ^ await disable, Is.True);
            var finalStatus = await db.Set<PaymentCard>().AsNoTracking().SingleAsync(x => x.PublicId == secondCard.PublicId);
            var current = await db.Set<RenewalAuthorization>().AsNoTracking().AnyAsync(x => x.PaymentCardId == secondCard.Id && x.RevokedAt == null);
            Assert.That(current && finalStatus.Status != PaymentCardStatus.Active, Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}