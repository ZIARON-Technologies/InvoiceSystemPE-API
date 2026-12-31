using InvoiceSystemPE.Application.Integrations;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.IntegrationTests.TestDoubles;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Pruebas de subscription repository.
/// </summary>
[TestFixture]
public class SubscriptionRepositoryTests
{
    /// <summary>Una creación concurrente nunca deja claves activas tras desactivar la empresa.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Creation_of_password_and_deactivation_coordinate_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta", ContactEmail = "cuenta@example.invalid", Active = true };
            var owner = User(100, "propietario@example.invalid");
            owner.Id = 0;
            var company = Company(10, 0, "20131312955");
            company.Id = 0;
            company.Account = account;
            var plan = await db.Plans.SingleAsync(x => x.Code == "PRO");
            db.AddRange(company, new AccountUser { Account = account, User = owner, IsOwner = true }, new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
            await db.SaveChangesAsync();
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var security = new SecurityRepository(first);
            var service = new ApiKeyService(new ApiKeyRepository(first), security, new SubscriptionService(new SubscriptionRepository(first), security, new FixedRequestLanguage(), TimeProvider.System), new PasswordHasher(), TimeProvider.System, new CompanyRepository(first), new UserRepository(first), new CustomerWithoutRequest());
            var create = service.CreateAsync(company.Id, owner.PublicId, new ApiKeyRequest("Integración", ApiKeyEnvironment.Test, null, true, false));
            var deactivate = new CompanyRepository(second).DeactivateWithAuditAsync(company.Id, owner.PublicId, DateTime.UtcNow);
            await Task.WhenAll((Task)create, deactivate).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await deactivate, Is.True);
                Assert.That(await db.ApiKeys.AsNoTracking().AnyAsync(x => x.CompanyId == company.Id && !x.Revoked), Is.False);
                Assert.That((await db.Companies.AsNoTracking().SingleAsync(x => x.Id == company.Id)).Active, Is.False);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>La desactivación conserva datos, revoca solo claves propias y registra al propietario.</summary>
    [Test]
    public async Task Deactivate_company_revokes_its_integrations_and_audits()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        var account = new Account { Id = 1, Active = true };
        var owner = User(100, "propietario@ejemplo.pe");
        var otherPerson = User(101, "otro@ejemplo.pe");
        var company = Company(10, account.Id, "20111111111");
        var otherCompany = Company(11, account.Id, "20222222222");
        var password = new ApiKey { AccountId = account.Id, CompanyId = company.Id, Prefix = "own", KeyHash = "hash" };
        var otherPassword = new ApiKey { AccountId = account.Id, CompanyId = otherCompany.Id, Prefix = "otra", KeyHash = "hash" };
        context.AddRange(account, owner, otherPerson, company, otherCompany, password, otherPassword, new AccountUser { Account = account, User = owner, IsOwner = true });
        await context.SaveChangesAsync();
        var repo = new CompanyRepository(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repo.DeactivateWithAuditAsync(company.Id, otherPerson.PublicId, DateTime.UtcNow), Is.False);
            Assert.That(await repo.DeactivateWithAuditAsync(company.Id, owner.PublicId, DateTime.UtcNow), Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(company.Active, Is.False);
            Assert.That(password.Revoked, Is.True);
            Assert.That(otherPassword.Revoked, Is.False);
            Assert.That(await context.Audits.CountAsync(x => x.Action == "company.deactivate" && x.UserId == owner.Id), Is.EqualTo(1));
        }
    }
    /// <summary>El consumo usa la fecha de registro y un intervalo cerrado-abierto, no la fecha fiscal retroactiva.</summary>
    [Test]
    public async Task Usage_uses_record_and_respects_limits_of_period()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        context.Companies.Add(Company(10, 1, "20111111111"));
        var despatchAdvice = new DespatchAdvice { CompanyId = 10, IssueDate = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) };
        context.DespatchAdvices.Add(despatchAdvice);
        await context.SaveChangesAsync();
        var repository = new SubscriptionRepository(context);

        var (_, _, monthDocuments) = await repository.UsagesAsync(1, despatchAdvice.CreatedAt, despatchAdvice.CreatedAt.AddTicks(1));
        var (_, _, monthDocumentExcluded) = await repository.UsagesAsync(1, despatchAdvice.CreatedAt.AddTicks(-1), despatchAdvice.CreatedAt);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(monthDocuments, Is.EqualTo(1));
            Assert.That(monthDocumentExcluded, Is.Zero);
        }
    }

    /// <summary>
    /// El consumo cuenta a cada persona una sola vez y excluye las anulaciones lógicas.
    /// </summary>
    [Test]
    public async Task Usages_account_one_person_only_one_time_and_excludes_voidings_logical()
    {
        var context = CreateContext();
        var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "cuenta@ejemplo.pe" };
        var firstCompany = Company(10, account.Id, "20111111111");
        var secondCompany = Company(11, account.Id, "20222222222");
        var owner = User(100, "propietaria@ejemplo.pe");
        var invited = User(101, "invitada@ejemplo.pe");
        var withdrawn = User(102, "retirada@ejemplo.pe");

        context.AddRange(account, firstCompany, secondCompany, owner, invited, withdrawn);
        context.UserAccounts.Add(new AccountUser { AccountId = account.Id, UserId = owner.Id, IsOwner = true });
        context.UserCompanies.AddRange(
            new CompanyUser { CompanyId = firstCompany.Id, UserId = owner.Id },
            new CompanyUser { CompanyId = firstCompany.Id, UserId = invited.Id },
            new CompanyUser { CompanyId = secondCompany.Id, UserId = invited.Id },
            new CompanyUser { CompanyId = firstCompany.Id, UserId = withdrawn.Id, VoidedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var repository = new SubscriptionRepository(context);
        var (_, users, _) = await repository.UsagesAsync(account.Id, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(users, Is.EqualTo(2));
            Assert.That(await repository.QuotaUsaUserAsync(account.Id, invited.Id), Is.True);
            Assert.That(await repository.QuotaUsaUserAsync(account.Id, withdrawn.Id), Is.False);
        }
    }

    /// <summary>Una empresa inactiva libera cupos sin borrar el consumo de documentos ya registrados.</summary>
    [Test]
    public async Task Company_inactive_not_consume_quotas_but_keeps_the_usage_historical()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(), x => x.EnableNullChecks(false)).Options;
        await using var context = new AppDbContext(options, new CurrentCompany());
        var active = Company(10, 1, "20111111111");
        var inactive = Company(11, 1, "20222222222");
        inactive.Active = false;
        var invited = User(101, "invitada@ejemplo.pe");
        var despatchAdvice = new DespatchAdvice { CompanyId = inactive.Id };
        context.AddRange(active, inactive, invited, despatchAdvice, new CompanyUser { CompanyId = inactive.Id, UserId = invited.Id });
        await context.SaveChangesAsync();
        var repository = new SubscriptionRepository(context);
        var (companies, users, documents) = await repository.UsagesAsync(1, despatchAdvice.CreatedAt, despatchAdvice.CreatedAt.AddTicks(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(companies, Is.EqualTo(1));
            Assert.That(users, Is.Zero);
            Assert.That(documents, Is.EqualTo(1));
            Assert.That(await repository.QuotaUsaUserAsync(1, invited.Id), Is.False);
        }
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options, new CurrentCompany());
    }

    private static Company Company(int id, int accountId, string ruc)
    {
        return new Company
        {
            Id = id,
            AccountId = accountId,
            Ruc = ruc,
            LegalName = "Empresa de prueba",
            Address = "Dirección de prueba",
            Department = "Lima",
            Province = "Lima",
            District = "Lima",
            Ubigeo = "150101"
        };
    }

    private static AppUser User(int id, string email)
    {
        return new AppUser { Id = id, Email = email, Names = "Nombre", PaternalSurname = "Paterno", MaternalSurname = "Materno", PasswordHash = "hash" };
    }
}