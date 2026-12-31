using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Domain.Exceptions;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Consulta de planes con repositorios y modelo EF reales en memoria.</summary>
[TestFixture]
public sealed partial class PlanQuoteTests
{
    private static readonly Guid TestDestination = Guid.NewGuid();

    private sealed class FakeAuditClient : ICurrentClient
    {
        /// <summary>IP del cliente.</summary>
        public string Ip
        {
            get
            {
                return "203.0.113.7";
            }
        }

        /// <summary>Agente del navegador (User-Agent).</summary>
        public string Browser
        {
            get
            {
                return null;
            }
        }
    }

    private sealed class FakeChargeEvent(string type = "charge.creation.succeeded") : IEventGateway
    {
        public Task<GatewayEvent> QueryEventAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(type.StartsWith("refund.", StringComparison.Ordinal)
                ? new GatewayEvent(id, type, "ref_test_123", "chr_test_123")
                : new GatewayEvent(id, type, "chr_test_123"));
        }
    }

    private sealed class FakeChargeGateway : IChargeGateway
    {
        public int Calls { get; private set; }
        public bool FailureAfterCreate { get; init; }
        public bool InDispute { get; init; }
        public GatewayCharge Charge { get; private set; }

        public void UpdateCharge(GatewayCharge charge)
        {
            Charge = charge;
        }

        public bool Available()
        {
            return true;
        }

        public Task<GatewayCharge> CreateAsync(GatewayChargeRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            var cents = (long)(request.Amount * 100);
            Charge = new GatewayCharge("chr_test_123", cents, cents, "PEN", request.OrderId, true, true, InDispute, 0);
            if (FailureAfterCreate)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(Charge);
        }

        public Task<GatewayCharge> QueryAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Charge);
        }
    }

    private sealed class FakeThreeDsChargeGateway : IChargeGateway
    {
        public int Creations { get; private set; }
        public int Continuations { get; private set; }
        public bool ContinuationFailure { get; init; }
        public bool ConfiguredContract { get; init; } = true;
        private GatewayCharge charge;

        public bool Available()
        {
            return true;
        }

        public bool AvailableAuthentication()
        {
            return ConfiguredContract;
        }

        public Task<GatewayCharge> CreateAsync(GatewayChargeRequest request, CancellationToken cancellationToken = default)
        {
            Creations++;
            throw new AuthenticationChallengeException();
        }

        public Task<GatewayCharge> ContinueAsync(GatewayChargeRequest request, Culqi3DsAuthenticationData authentication, CancellationToken cancellationToken = default)
        {
            Continuations++;
            var cents = (long)(request.Amount * 100);
            charge = new GatewayCharge("chr_test_3ds", cents, cents, "PEN", request.OrderId, true, true, false, 0);
            if (ContinuationFailure)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(charge);
        }

        public Task<GatewayCharge> QueryAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(charge);
        }
    }

    private sealed class FakeScanner(FileScanResult result = FileScanResult.WithoutDetections) : IFileScanner
    {
        public bool IsConfigured()
        {
            return result != FileScanResult.NotAvailable;
        }

        public Task<FileScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(result);
        }
    }

    private sealed class FakeVoucherStore : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
        {
            Files[path] = content;
            return Task.CompletedTask;
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.GetValueOrDefault(path));
        }
    }

    private sealed class FakeAudit : IAuditLog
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

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }

    private sealed class FakeIzipaySessionGateway(bool failure) : IIzipaySessionGateway
    {
        public int Calls { get; private set; }

        public bool Available()
        {
            return true;
        }

        public IzipayPublicData PublicData()
        {
            return new IzipayPublicData("4001061", null, null);
        }

        public Task<string> GenerateAsync(string transaction, string order, decimal amount, CancellationToken cancellationToken = default)
        {
            Calls++;
            return failure ? throw new HttpRequestException("Respuesta de prueba perdida.") : Task.FromResult(new string('T', 255));
        }
    }

    private sealed class FakeGateway : IOrderGateway, IEventGateway
    {
        public int Calls { get; private set; }
        public bool Failure { get; init; }
        public bool FailureAfterCreate { get; init; }
        public bool IncorrectAmount { get; init; }
        public string StatusQuery { get; set; } = "paid";
        public string Reference { get; init; } = "ord_test_123";
        public bool AlterAmountOnQuery { get; init; }
        public GatewayOrder CreatedOrder { get; private set; }
        public string EventType { get; init; } = "order.status.changed";

        public Task<GatewayEvent> QueryEventAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new GatewayEvent(id, EventType, CreatedOrder.Id));
        }

        public bool Available()
        {
            return true;
        }

        public string PublicKey()
        {
            return "pk_test_ficticia";
        }

        public Task<GatewayOrder> CreateAsync(GatewayOrderRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Failure)
            {
                throw new HttpRequestException("Respuesta no recibida");
            }

            var cents = (long)(request.Amount * 100) + (IncorrectAmount ? 1 : 0);

            CreatedOrder = new GatewayOrder(Reference, cents, "PEN", request.OrderId.ToString("N"), "pending");

            if (FailureAfterCreate)
            {
                throw new HttpRequestException("Respuesta no recibida después de crear la orden.");
            }

            return Task.FromResult(CreatedOrder);
        }

        public Task<GatewayOrder> QueryAsync(string reference, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CreatedOrder with { Status = StatusQuery, Cents = CreatedOrder.Cents + (AlterAmountOnQuery ? 1 : 0) });
        }
    }

    private static CheckoutRequest Confirm(SubscriptionOrderDetail order)
    {
        return new CheckoutRequest("+51999999999", true, new CheckoutTerms(order.PlanCode, order.Cycle, order.Amount, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi));
    }

    private static AppDbContext CreateContext()
    {
        var company = new CurrentCompany();
        company.Set(1);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        return new AppDbContext(options, company);
    }

    private static Guid PrepareData(AppDbContext db)
    {
        db.Set<TransferDestination>().Add(new TransferDestination { PublicId = TestDestination, FinancialInstitution = new FinancialInstitution { Code = "BANCO-DESTINO", Name = "Banco de prueba" }, Entity = "Banco de prueba", Holder = "Titular de prueba", Currency = "PEN", AccountNumber = "123456789" });
        var user = new AppUser { Id = 1, Email = "dueno@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash" };
        var account = new Account { Id = 1, Name = "Cuenta", ContactEmail = "dueno@example.invalid" };
        var test = new SubscriptionPlan { Id = 1, Code = "TRIAL", Name = "Prueba", Description = "Plan de prueba" };
        var basic = new SubscriptionPlan { Id = 2, Code = "BASIC", Name = "Básico", Description = "Plan", MonthlyPrice = 39, AnnualPrice = 390 };
        db.Users.Add(user);
        db.Accounts.Add(account);
        db.UserAccounts.Add(new AccountUser { Account = account, AccountId = 1, User = user, UserId = 1, IsOwner = true });
        db.Companies.Add(new Company { Id = 1, Account = account, AccountId = 1, Ruc = "20131312955", LegalName = "Empresa", Address = "Av. Prueba 123", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101" });
        db.Plans.AddRange(test, basic);
        db.Subscriptions.Add(new Subscription { Account = account, AccountId = 1, Plan = test, PlanId = 1, Status = SubscriptionStatus.Test, StartDate = DateTime.UtcNow, TestEnd = DateTime.UtcNow.AddDays(30) });

        return user.PublicId;
    }

    private static PlanQuoteService CreateService(AppDbContext db)
    {
        return new PlanQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System);
    }

    private static SubscriptionOrderService CreateOrderService(AppDbContext db)
    {
        return new SubscriptionOrderService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), new SubscriptionOrderRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), CreateService(db), new ChangeQuoteService(new CompanyRepository(db), new SecurityRepository(db), new SubscriptionRepository(db), TimeProvider.System, new CouponRepository(db)), new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
    }

    private static CheckoutService CreateCheckout(AppDbContext db, IOrderGateway gateway)
    {
        return new CheckoutService(new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), CreateService(db), CreateOrderService(db), gateway, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
    }

    private static TokenizedChargesService CreateCharges(AppDbContext db, IChargeGateway gateway)
    {
        return new TokenizedChargesService(new CompanyRepository(db), new SecurityRepository(db), new UserRepository(db), new PaymentAttemptRepository(db), new VerifiedPaymentRepository(db), new PaymentApplicationRepository(db), new CouponRepository(db), CreateService(db), CreateOrderService(db), gateway, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
    }
}