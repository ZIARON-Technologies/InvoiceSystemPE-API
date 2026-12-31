using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.WebAPI.Public.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Reflection;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.IntegrationTests.Seed;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica la autenticación real de API keys frente al ambiente y estado de la empresa.</summary>
[TestFixture]
public sealed class ApiKeyEnvironmentTests
{
    /// <summary>El uso de la clave se confirma en SQL y la revocación impide la siguiente solicitud.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Password_revoked_leaves_of_work_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(text));
                });
            });
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            using var scope = factory.Services.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var account = new Account { Name = "Cuenta", ContactEmail = "cuenta@example.invalid", Active = true };
            var company = new Company { Account = account, Ruc = "20131312955", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Environment = SunatEnvironment.Beta, Active = true };
            var plan = await db.Plans.SingleAsync(x => x.Code == "PRO");
            var password = "isp_test_abcdef1234_clave-ficticia-para-prueba";
            var apiKey = new ApiKey { Account = account, Company = company, Name = "Integración", Prefix = "abcdef1234", KeyHash = hasher.Generate(password), Environment = ApiKeyEnvironment.Test, AllowsQuery = true };
            db.AddRange(apiKey, new Subscription { Account = account, Plan = plan, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
            await db.SaveChangesAsync();
            client.DefaultRequestHeaders.Add("X-Api-Key", password);
            using (Assert.EnterMultipleScope())
            {
                Assert.That((await client.GetAsync($"/api/v1/documents/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
                Assert.That((await db.ApiKeys.AsNoTracking().SingleAsync(x => x.Id == apiKey.Id)).LastUsedAt, Is.Not.Null);
            }
            plan.AllowsApi = false;
            await db.SaveChangesAsync();
            Assert.That((await client.GetAsync($"/api/v1/documents/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            plan.AllowsApi = true;
            await db.SaveChangesAsync();
            apiKey.Revoked = true;
            await db.SaveChangesAsync();
            Assert.That((await client.GetAsync($"/api/v1/documents/{Guid.NewGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    /// <summary>Dos claves autenticadas tienen cuotas independientes aunque compartan IP.</summary>
    [Test]
    public async Task Limit_by_integration_not_reveals_nor_shares_the_password()
    {
        var dataBase = $"cuotas-{Guid.NewGuid()}";
        await using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimit:IntegrationApiRequestsPerWindow", "1");
            builder.UseSetting("RateLimit:GeneralRequestsPerWindow", "100");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });

        var first = "isp_test_abcdef1234_clave_ficticia-para-prueba";
        var second = "isp_test_abcdef5678_clave_ficticia-para-prueba";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
            db.Accounts.Add(account);
            db.Companies.Add(new Company { Id = 1, Account = account, AccountId = 1, Ruc = "20131312955", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Environment = SunatEnvironment.Beta, Active = true });
            db.Plans.Add(new SubscriptionPlan { Id = 1, Code = "PRO", Name = "Pro", Description = "Prueba", AllowsApi = true });
            db.Subscriptions.Add(new Subscription { AccountId = 1, PlanId = 1, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.AddRange(new ApiKey { AccountId = 1, CompanyId = 1, Name = "Uno", Prefix = "abcdef1234", KeyHash = hasher.Generate(first), Environment = ApiKeyEnvironment.Test, AllowsQuery = true }, new ApiKey { AccountId = 1, CompanyId = 1, Name = "Dos", Prefix = "abcdef5678", KeyHash = hasher.Generate(second), Environment = ApiKeyEnvironment.Test, AllowsQuery = true });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        async Task<HttpResponseMessage> Query(string password)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/documents/{Guid.NewGuid()}");
            request.Headers.Add("X-Api-Key", password);
            return await client.SendAsync(request);
        }

        using var firstUse = await Query(first);
        using var excess = await Query(first);
        using var otherPassword = await Query(second);
        using var limitError = JsonDocument.Parse(await excess.Content.ReadAsStringAsync());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstUse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(excess.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(otherPassword.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await excess.Content.ReadAsStringAsync(), Does.Not.Contain(first));
            Assert.That(limitError.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(limitError.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("429"));
            Assert.That(limitError.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var subscription = await db.Subscriptions.SingleAsync();
            subscription.Status = SubscriptionStatus.Test;
            subscription.TestEnd = DateTime.UtcNow.AddDays(1);
            await db.SaveChangesAsync();
        }

        using var queryInTest = await Query(second);
        Assert.That(queryInTest.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>Cada acción pública HTTP declara el permiso correspondiente al método.</summary>
    [Test]
    public void Actions_public_declare_permission_of_query_or_issuance()
    {
        var controllers = typeof(WebAPI.Program).Assembly.GetTypes().Where(x => x.IsClass && !x.IsAbstract && x.Namespace?.StartsWith("InvoiceSystemPE.WebAPI.Public.V1", StringComparison.Ordinal) == true && typeof(ControllerBase).IsAssignableFrom(x)).ToArray();
        Assert.That(controllers, Is.Not.Empty);
        foreach (var controller in controllers)
        {
            var actions = controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Where(x => x.GetCustomAttributes<HttpMethodAttribute>().Any());
            foreach (var action in actions)
            {
                var methods = action.GetCustomAttributes<HttpMethodAttribute>().SelectMany(x => x.HttpMethods).ToArray();
                Assert.That(methods, Is.Not.Empty, $"{controller.Name}.{action.Name}");
                Assert.That(methods.All(x => x is "GET" or "POST"), Is.True, $"Define la política para {controller.Name}.{action.Name}");
                var expected = methods.All(x => x == "GET") ? PublicApiPermissions.Query : PublicApiPermissions.Issuance;
                Assert.That(action.GetCustomAttributes<AuthorizeAttribute>().Any(x => x.Policy == expected), Is.True, $"Falta {expected} en {controller.Name}.{action.Name}");
            }
        }
    }

    private sealed class FakeStore : IFileStorage
    {
        public Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(System.Text.Encoding.UTF8.GetBytes(path));
        }
    }

    private sealed class FakePdf : IDocumentPdfGenerator
    {
        public byte[] Generate(Document document, Company company, DocumentPdfFormat format, byte[] logo = null)
        {
            return System.Text.Encoding.UTF8.GetBytes($"pdf-{company.Id}");
        }
    }

    /// <summary>La clave de una empresa no permite consultar ni descargar comprobantes de otra empresa de la misma cuenta.</summary>
    [TestCase("")]
    [TestCase("/xml")]
    [TestCase("/cdr")]
    [TestCase("/pdf")]
    public async Task Documents_isolate_by_company_in_the_api_public(string resource)
    {
        var dataBase = $"aislamiento-{Guid.NewGuid()}";
        await using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
                services.RemoveAll<IFileStorage>();
                services.AddSingleton<IFileStorage, FakeStore>();
                services.RemoveAll<IDocumentPdfGenerator>();
                services.AddSingleton<IDocumentPdfGenerator, FakePdf>();
            });
        });

        var password = "isp_test_abcdef1234_clave_ficticia-para-prueba";
        var own = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        var despatchAdviceData = new DespatchAdviceData { Type = DespatchAdviceType.Sender, Series = "T001", IdempotencyKey = "despatch-request" };
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "prueba@example.invalid", Active = true };
            db.Accounts.Add(account);
            db.Companies.AddRange(
                new Company { Id = 1, Account = account, AccountId = 1, Ruc = "20131312955", LegalName = "Empresa 1", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Environment = SunatEnvironment.Beta, Active = true },
                new Company { Id = 2, Account = account, AccountId = 1, Ruc = "20131312956", LegalName = "Empresa 2", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Environment = SunatEnvironment.Beta, Active = true });
            db.Plans.Add(new SubscriptionPlan { Id = 1, Code = "PRO", Name = "Pro", Description = "Prueba", AllowsApi = true });
            db.Subscriptions.Add(new Subscription { AccountId = 1, PlanId = 1, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.Add(new ApiKey { AccountId = 1, CompanyId = 1, Name = "Integración", Prefix = "abcdef1234", KeyHash = hasher.Generate(password), Environment = ApiKeyEnvironment.Test, AllowsQuery = true, AllowsIssuance = true });
            db.Documents.AddRange(
                new Document { PublicId = own, CompanyId = 1, DocumentType = "01", Series = "F001", Number = 1, CustomerDocumentType = "6", CustomerDocumentNumber = "20131312955", CustomerName = "Customer", AmountInWords = "CERO SOLES", XmlPath = "own.xml", CdrPath = "own.zip" },
                new Document { PublicId = foreign, CompanyId = 2, DocumentType = "01", Series = "F001", Number = 1, CustomerDocumentType = "6", CustomerDocumentNumber = "20131312955", CustomerName = "Customer", AmountInWords = "CERO SOLES", XmlPath = "foreign.xml", CdrPath = "foreign.zip" });
            db.Set<DespatchAdvice>().Add(new DespatchAdvice { CompanyId = 1, Type = DespatchAdviceType.Sender, Series = "T001", Number = 1, IdempotencyKey = despatchAdviceData.IdempotencyKey, IdempotencyFingerprint = RequestFingerprint.Calculate(despatchAdviceData), RecipientDocumentType = "6", RecipientDocumentNumber = "20131312955", RecipientName = "Customer", DepartureAddress = "Partida", ArrivalAddress = "Llegada", DepartureUbigeo = "150101", ArrivalUbigeo = "150101", TransferReason = "01", TransportMode = "02", WeightUnit = "KGM" });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Api-Key", password);
        using var ownResponse = await client.GetAsync($"/api/v1/documents/{own}{resource}");
        using var foreignResponse = await client.GetAsync($"/api/v1/documents/{foreign}{resource}");

        using var duplicate = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/documents/{own}{resource}");
        duplicate.Headers.TryAddWithoutValidation("X-Api-Key", [password, password]);
        using var duplicateResponse = await client.SendAsync(duplicate);

        using var oversized = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/documents/{own}{resource}");
        oversized.Headers.TryAddWithoutValidation("X-Api-Key", new string('a', 257));
        using var oversizedResponse = await client.SendAsync(oversized);
        using var withoutDespatchAdvicePassword = await client.PostAsync("/api/v1/despatch-advices", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        var despatchAdviceError = await withoutDespatchAdvicePassword.Content.ReadAsStringAsync();
        using var jsonDespatchAdviceError = JsonDocument.Parse(despatchAdviceError);
        using var repeatedDespatchAdvice = await client.PostAsJsonAsync("/api/v1/despatch-advices", despatchAdviceData);
        using var differentDespatchAdvice = await client.PostAsJsonAsync("/api/v1/despatch-advices", despatchAdviceData with { Observations = "Datos distintos" });
        using var despatchAdviceConflict = JsonDocument.Parse(await differentDespatchAdvice.Content.ReadAsStringAsync());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var key = await db.ApiKeys.SingleAsync();
            key.AllowsIssuance = false;
            await db.SaveChangesAsync();
        }

        using var issuanceWithoutPermission = await client.PostAsync("/api/v1/documents", null);
        using var despatchAdviceWithoutPermission = await client.PostAsync("/api/v1/despatch-advices", null);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var key = await db.ApiKeys.SingleAsync();
            key.AllowsQuery = false;
            key.AllowsIssuance = true;
            await db.SaveChangesAsync();
        }

        using var queryWithoutPermission = await client.GetAsync($"/api/v1/documents/{own}{resource}");
        using var despatchAdviceWithoutQuery = await client.GetAsync($"/api/v1/despatch-advices/{Guid.NewGuid()}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ownResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(foreignResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(duplicateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(oversizedResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(withoutDespatchAdvicePassword.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(despatchAdviceError, Does.Contain("idempotencyKey"));
            Assert.That(jsonDespatchAdviceError.RootElement.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
            Assert.That(jsonDespatchAdviceError.RootElement.GetProperty("messageCodes").GetProperty("idempotencyKey")[0].GetString(), Is.EqualTo("PublicApi.GuideIdempotencyRequired"));
            Assert.That(repeatedDespatchAdvice.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(differentDespatchAdvice.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(despatchAdviceConflict.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(despatchAdviceConflict.RootElement.GetProperty("message").GetString(), Is.Not.Empty);
            Assert.That(despatchAdviceConflict.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("409"));
            Assert.That(issuanceWithoutPermission.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(despatchAdviceWithoutPermission.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(queryWithoutPermission.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(despatchAdviceWithoutQuery.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }
    }

    /// <summary>La clave solo funciona si empresa, cuenta y ambiente corresponden a su integración.</summary>
    [TestCase(ApiKeyEnvironment.Test, SunatEnvironment.Beta, true, true, HttpStatusCode.NotFound)]
    [TestCase(ApiKeyEnvironment.Test, SunatEnvironment.Production, true, true, HttpStatusCode.Unauthorized)]
    [TestCase(ApiKeyEnvironment.Production, SunatEnvironment.Beta, true, true, HttpStatusCode.Unauthorized)]
    [TestCase(ApiKeyEnvironment.Production, SunatEnvironment.Production, true, true, HttpStatusCode.NotFound)]
    [TestCase(ApiKeyEnvironment.Test, SunatEnvironment.Beta, false, true, HttpStatusCode.Unauthorized)]
    [TestCase(ApiKeyEnvironment.Test, SunatEnvironment.Beta, true, false, HttpStatusCode.Unauthorized)]
    public async Task Password_valid_against_its_company(ApiKeyEnvironment keyEnvironment, SunatEnvironment companyEnvironment, bool activeCompany, bool activeAccount, HttpStatusCode expected)
    {
        var dataBase = $"apikey-{Guid.NewGuid()}";
        await using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });

        var passwordType = keyEnvironment == ApiKeyEnvironment.Test ? "test" : "live";
        var password = $"isp_{passwordType}_abcdef1234_clave-ficticia-para-prueba";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var account = new Account { Id = 1, Name = "Cuenta de prueba", ContactEmail = "prueba@example.invalid", Active = activeAccount };
            var company = new Company { Id = 1, Account = account, AccountId = 1, Ruc = "20131312955", LegalName = "Empresa de prueba", Address = "Av. Prueba 123", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101", Environment = companyEnvironment, Active = activeCompany };
            var plan = new SubscriptionPlan { Id = 1, Code = "PRO", Name = "Pro", Description = "Prueba", AllowsApi = true };
            db.Accounts.Add(account);
            db.Companies.Add(company);
            db.Plans.Add(plan);
            db.Subscriptions.Add(new Subscription { AccountId = 1, PlanId = 1, Status = SubscriptionStatus.Active, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
            db.ApiKeys.Add(new ApiKey { AccountId = 1, CompanyId = 1, Name = "Integración", Prefix = "abcdef1234", KeyHash = hasher.Generate(password), Environment = keyEnvironment, AllowsQuery = true, AllowsIssuance = true });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Api-Key", password);
        using var response = await client.GetAsync($"/api/v1/documents/{Guid.NewGuid()}");

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }
}