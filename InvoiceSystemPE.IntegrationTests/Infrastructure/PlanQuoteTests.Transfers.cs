using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Destinos de transferencia y revisión de vouchers.</summary>
public sealed partial class PlanQuoteTests
{
    /// <summary>Los destinos se crean y desactivan con permiso de plataforma y auditoría.</summary>
    [Test]
    public async Task Destinations_of_transfer_require_operator_authorized_and_keep_history()
    {
        await using var db = CreateContext();
        var operatorName = PrepareData(db);
        db.Set<TransferDestination>().RemoveRange(db.Set<TransferDestination>().Local);
        var user = db.Users.Local.Single();
        user.MfaEnabled = true;
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { User = user, Code = InvoiceSystemPE.Common.Security.PlatformPermissions.PaymentsConfigure });
        await db.SaveChangesAsync();
        var repo = new TransferDestinationRepository(db, new CustomerWithoutRequest());
        var service = new TransferDestinationService(repo, new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), new UserRepository(db), new PlatformPermissionRepository(db), new FakeAudit(), TimeProvider.System);
        var data = new TransferDestinationRequest("BANCO-DESTINO", "Empresa de prueba", "PEN", "123456789", "12345678901234567890");
        var created = await service.CreateAsync(operatorName, data);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Status, Is.True, created.Message);
            Assert.That((await service.ListAsync(operatorName)).Value, Has.Count.EqualTo(1));
            Assert.That((await service.DeactivateAsync(operatorName, created.Value.PublicId)).Status, Is.True);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await service.DeactivateAsync(operatorName, created.Value.PublicId)).Status, Is.False);
            Assert.That((await repo.ListAsync(false)), Is.Empty);
            Assert.That((await repo.ListAsync(true)).Single().Active, Is.False);
            Assert.That(await db.Audits.CountAsync(x => x.EntityId == created.Value.PublicId.ToString()), Is.EqualTo(2));
            Assert.That(await db.Audits.AnyAsync(x => x.Detail != null && x.Detail.Contains(data.AccountNumber)), Is.False);
            Assert.That((await service.CreateAsync(Guid.NewGuid(), data)).Status, Is.False);
        }
    }

    /// <summary>El titular consulta destinos configurados sin registrar ni aprobar pagos.</summary>
    [Test]
    public async Task Information_of_transfer_only_sample_destinations_valid_to_holder()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var options = new TransferOptions { Enabled = true, MaxBytesVoucher = 100, MaxVoucherRequestBytes = 200 };
        var configured = db.Set<TransferDestination>().Local.Single();
        configured.Holder = "Empresa de prueba";
        configured.Cci = "12345678901234567890";
        await db.SaveChangesAsync();
        var destinations = new TransferDestinationRepository(db, new CustomerWithoutRequest());
        var service = new TransferInformationService(new CompanyRepository(db), destinations, options, new FakeScanner());
        var result = await service.GetAsync(1, owner);
        var foreign = await service.GetAsync(1, Guid.NewGuid());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.Configured, Is.True);
            Assert.That(result.Value.Accounts.Single().Currency, Is.EqualTo("PEN"));
            Assert.That(foreign.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
        }
        var methods = new PaymentAvailabilityService(service, new FakeGateway(), new FakeChargeGateway(), new CheckoutOptions { ValidityMinutes = 30 });
        var availableItems = await methods.GetAsync(1, owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(availableItems.Status, Is.True);
            Assert.That(availableItems.Value.ConfiguredTestCheckout, Is.True);
            Assert.That(availableItems.Value.ConfiguredTestCharge, Is.True);
            Assert.That(availableItems.Value.ConfiguredTransfer, Is.True);
            Assert.That((await methods.GetAsync(1, Guid.NewGuid())).Status, Is.False);
        }
        var withoutValidity = await new PaymentAvailabilityService(service, new FakeGateway(), new FakeChargeGateway(), new CheckoutOptions()).GetAsync(1, owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutValidity.Value.ConfiguredTestCheckout, Is.False);
            Assert.That(withoutValidity.Value.ConfiguredTestCharge, Is.False);
        }
        var withoutScanner = await new TransferInformationService(new CompanyRepository(db), destinations, options, new FakeScanner(FileScanResult.NotAvailable)).GetAsync(1, owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutScanner.Value.Configured, Is.False);
            Assert.That(withoutScanner.Value.Accounts, Is.Empty);
        }
        options.Enabled = false;
        var disabled = await service.GetAsync(1, owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(disabled.Value.Configured, Is.False);
            Assert.That(disabled.Value.Accounts, Is.Empty);
        }
    }

    /// <summary>Un análisis fallido o con detección no guarda el voucher.</summary>
    [TestCase(FileScanResult.DetectedThreat)]
    [TestCase(FileScanResult.NotAvailable)]
    public async Task Voucher_requires_a_scan_successful(FileScanResult scanResult)
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var storage = new FakeVoucherStore();
        var service = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new TransferVoucherRepository(db, storage), new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(scanResult), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);

        var result = await service.RegisterAsync(1, owner, order.Value.PublicId, TestDestination, true, Confirm(order.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10, 1]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(await db.Set<TransferVoucher>().CountAsync(), Is.Zero);
            Assert.That(storage.Files, Is.Empty);
        }
    }

    /// <summary>El voucher se conserva privado y no activa el plan ni permite preparar otro pago pendiente.</summary>
    [Test]
    public async Task Voucher_requires_owner_acceptance_and_not_active_plan()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var orderService = CreateOrderService(db);
        var first = await orderService.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var second = await orderService.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var storage = new FakeVoucherStore();
        var service = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new TransferVoucherRepository(db, storage), new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var terms = Confirm(first.Value).Terms;
        byte[] image = [137, 80, 78, 71, 13, 10, 26, 10, 1];

        var foreign = await service.RegisterAsync(1, Guid.NewGuid(), first.Value.PublicId, TestDestination, true, terms, image);
        var withoutAccept = await service.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, false, terms, image);
        var invalid = await service.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, true, terms, [1, 2, 3]);
        var withoutDestination = await service.RegisterAsync(1, owner, first.Value.PublicId, Guid.Empty, true, terms, image);
        var unknownDestination = await service.RegisterAsync(1, owner, first.Value.PublicId, Guid.NewGuid(), true, terms, image);
        var firstVoucher = await service.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, true, terms, image);
        (await db.Set<TransferDestination>().SingleAsync()).Active = false;
        await db.SaveChangesAsync();
        var repeated = await service.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, true, terms, image);
        var differentDestination = await service.RegisterAsync(1, owner, first.Value.PublicId, Guid.NewGuid(), true, terms, image);
        var checkout = await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, second.Value.PublicId, Confirm(second.Value));
        var audit = new FakeAudit();
        var review = new VoucherReviewService(new TransferVoucherRepository(db, storage), new UserRepository(db), storage, audit, new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
        var listWithoutMfa = await review.ListAsync(owner, 1, 20);
        var downloadWithoutMfa = await review.DownloadAsync(owner, firstVoucher.Value.PublicId);
        (await db.Users.SingleAsync()).MfaEnabled = true;
        await db.SaveChangesAsync();
        var list = await review.ListAsync(owner, 1, 20);
        var file = await review.DownloadAsync(owner, firstVoucher.Value.PublicId);
        storage.Files[storage.Files.Keys.Single()] = [0, 1, 2];
        var altered = await review.DownloadAsync(owner, firstVoucher.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.Status, Is.False);
            Assert.That(withoutAccept.Status, Is.False);
            Assert.That(invalid.Status, Is.False);
            Assert.That(withoutDestination.Status, Is.False);
            Assert.That(unknownDestination.Status, Is.False);
            Assert.That(firstVoucher.Status, Is.True);
            Assert.That(firstVoucher.Value.ReviewPending, Is.True);
            Assert.That(firstVoucher.Value.DestinationId, Is.EqualTo(TestDestination));
            Assert.That(repeated.Value.PublicId, Is.EqualTo(firstVoucher.Value.PublicId));
            Assert.That(differentDestination.Status, Is.False);
            Assert.That(storage.Files, Has.Count.EqualTo(1));
            Assert.That((await db.Subscriptions.SingleAsync()).Status, Is.EqualTo(SubscriptionStatus.Test));
            Assert.That(await db.Set<VerifiedPayment>().CountAsync(), Is.Zero);
            Assert.That(checkout.Status, Is.False);
            Assert.That(listWithoutMfa.Status, Is.False);
            Assert.That(downloadWithoutMfa.Status, Is.False);
            Assert.That(list.Value.Total, Is.EqualTo(1));
            Assert.That(list.Value.Items.Single().Destination.PublicId, Is.EqualTo(TestDestination));
            Assert.That(file.Value.ContentType, Is.EqualTo("application/octet-stream"));
            Assert.That(file.Value.Content, Is.EqualTo(image));
            Assert.That(altered.Status, Is.False);
            Assert.That(audit.Records, Has.Count.EqualTo(2));
        }
    }

    /// <summary>Una transferencia ya realizada puede reportarse si su destino fue desactivado.</summary>
    [Test]
    public async Task Voucher_allows_destination_historical_without_approve_the_payment()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        await db.SaveChangesAsync();
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        (await db.Set<TransferDestination>().SingleAsync()).Active = false;
        await db.SaveChangesAsync();
        var storage = new FakeVoucherStore();
        var service = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), new TransferVoucherRepository(db, storage), new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var result = await service.RegisterAsync(1, owner, order.Value.PublicId, TestDestination, true, Confirm(order.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True, result.Message);
            Assert.That(result.Value.ReviewPending, Is.True);
            Assert.That(result.Value.ActiveDestination, Is.False);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
        }
    }

    /// <summary>Una transferencia de cambio exige aceptación y revisión independiente antes de programarse.</summary>
    [Test]
    public async Task Voucher_of_change_program_only_to_be_approved()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<FinancialInstitution>().Add(new FinancialInstitution { Code = "BANCO1", Name = "Entidad de prueba" });
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var current = await db.Subscriptions.SingleAsync();
        var start = DateTime.UtcNow.AddDays(-10);
        var end = start.AddDays(30);
        current.Status = SubscriptionStatus.Active;
        current.StartDate = start;
        current.EndDate = end;
        current.SubscriptionPeriod = new SubscriptionPeriod { AccountId = 1, PlanCode = "ANTERIOR", PlanName = "Anterior", Cycle = BillingCycle.Monthly, Amount = 35, Currency = "PEN", Start = start, End = end };
        await db.SaveChangesAsync();
        var service = CreateOrderService(db);
        var order = await service.CreateChangeAsync(1, owner, new ChangeOrderRequest("BASIC", BillingCycle.Annual, true, 390, Guid.NewGuid()));
        var storage = new FakeVoucherStore();
        var repo = new TransferVoucherRepository(db, storage);
        var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), service, new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        byte[] image = [137, 80, 78, 71, 13, 10, 26, 10, 1];
        var notAccepted = await reception.RegisterAsync(1, owner, order.Value.PublicId, TestDestination, true, Confirm(order.Value).Terms, image);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(notAccepted.Status, Is.False);
            Assert.That((await service.AcceptChangeAsync(1, owner, order.Value.PublicId, new ChangeAcceptanceRequest(true, order.Value))).Status, Is.True);
        }
        var voucher = await reception.RegisterAsync(1, owner, order.Value.PublicId, TestDestination, true, Confirm(order.Value).Terms, image);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(voucher.Status, Is.True);
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(1));
        }
        var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;

        var approved = await review.ResolveAsync(operatorName, voucher.Value.PublicId, new VoucherResolutionRequest(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(approved.Status, Is.True);
            Assert.That(await db.Subscriptions.CountAsync(), Is.EqualTo(2));
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync(x => x.TransferVoucherId != null)).Start, Is.EqualTo(end));
            Assert.That((await review.ResolveAsync(operatorName, voucher.Value.PublicId, new VoucherResolutionRequest(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 390m))).Status, Is.False);
        }
    }

    /// <summary>Solo una revisión independiente por el importe exacto activa un único período.</summary>
    [Test]
    public async Task Approval_of_voucher_records_decision_and_active_plan_one_single_time()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Set<FinancialInstitution>().Add(new FinancialInstitution { Code = "BANCO1", Name = "Entidad de prueba" });
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
        var order = await CreateOrderService(db).CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var storage = new FakeVoucherStore();
        var repo = new TransferVoucherRepository(db, storage);
        var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var voucher = await reception.RegisterAsync(1, owner, order.Value.PublicId, TestDestination, true, Confirm(order.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);
        var request = new VoucherResolutionRequest(true, "Abono confirmado", "BANCO-DESTINO", "OPERACION-1", 39m);

        var nonexistentEntity = await review.ResolveAsync(operatorName, voucher.Value.PublicId, request with { BankEntity = "NO-EXISTE" });
        var differentEntity = await review.ResolveAsync(operatorName, voucher.Value.PublicId, request with { BankEntity = "BANCO1" });
        var differentBank = await db.Set<FinancialInstitution>().SingleAsync(x => x.Code == "BANCO1");
        var directRejection = await repo.ResolveAsync(voucher.Value.PublicId, operatorName, true, "Abono confirmado", differentBank.Id, new string('A', 64), 39m, DateTime.UtcNow);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(differentEntity.Status, Is.False);
            Assert.That(directRejection, Is.EqualTo(VoucherResolutionResult.Conflict));
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
            Assert.That((await repo.GetPendingAsync(voucher.Value.PublicId)), Is.Not.Null);
        }
        var wrongAmount = await review.ResolveAsync(operatorName, voucher.Value.PublicId, request with { ConfirmedAmount = 10m });
        var approved = await review.ResolveAsync(operatorName, voucher.Value.PublicId, request);
        var repeated = await review.ResolveAsync(operatorName, voucher.Value.PublicId, request);
        var status = await reception.GetAsync(1, owner, order.Value.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrongAmount.Status, Is.False);
            Assert.That(nonexistentEntity.Status, Is.False);
            Assert.That(approved.Status, Is.True);
            Assert.That(repeated.Status, Is.False);
            Assert.That(status.Value.Approved, Is.True);
            Assert.That((await db.Set<SubscriptionPeriod>().SingleAsync()).TransferVoucherId, Is.Not.Null);
            Assert.That(await db.Subscriptions.CountAsync(x => x.Status == SubscriptionStatus.Active), Is.EqualTo(1));
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.vouchers.approve"), Is.EqualTo(1));
        }
    }

    /// <summary>El rechazo conserva la evidencia y permite presentar una nueva orden sin activar el plan.</summary>
    [Test]
    public async Task Rejection_of_voucher_not_creates_period_and_releases_the_account()
    {
        await using var db = CreateContext();
        var owner = PrepareData(db);
        db.Users.Add(new AppUser { Id = 2, Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", MfaEnabled = true });
        db.Set<PlatformUserPermission>().Add(new PlatformUserPermission { UserId = 2, Code = PlatformPermissions.PaymentsResolve });
        await db.SaveChangesAsync();
        var operatorName = (await db.Users.SingleAsync(x => x.Id == 2)).PublicId;
        var orders = CreateOrderService(db);
        var first = await orders.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var second = await orders.CreateAsync(1, owner, new SubscriptionOrderRequest("BASIC", BillingCycle.Monthly, 39, Guid.NewGuid()));
        var storage = new FakeVoucherStore();
        var repo = new TransferVoucherRepository(db, storage);
        var reception = new TransferVoucherService(new CompanyRepository(db), new SecurityRepository(db), new PaymentAttemptRepository(db), repo, new CouponRepository(db), CreateService(db), CreateOrderService(db), new FakeScanner(), new TransferOptions { Enabled = true, MaxBytesVoucher = 1024 }, new CheckoutOptions { ValidityMinutes = 60 }, TimeProvider.System);
        var voucher = await reception.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, true, Confirm(first.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10, 1]);
        var review = new VoucherReviewService(repo, new UserRepository(db), storage, new FakeAudit(), new FinancialInstitutionRepository(db, new CustomerWithoutRequest()), TimeProvider.System);

        var beforeReview = await orders.ListAsync(1, owner, 1, 20);
        var rejection = await review.ResolveAsync(operatorName, voucher.Value.PublicId, new VoucherResolutionRequest(false, "No se encontró el abono", null, null, null));
        var afterReview = await orders.ListAsync(1, owner, 1, 20);
        var newEvidence = await reception.RegisterAsync(1, owner, first.Value.PublicId, TestDestination, true, Confirm(first.Value).Terms, [137, 80, 78, 71, 13, 10, 26, 10, 2]);
        var account = await db.Accounts.SingleAsync();
        var resolvedItems = await review.ListResolvedAsync(operatorName, account.PublicId, false, 1, 20);
        var approvedItems = await review.ListResolvedAsync(operatorName, account.PublicId, true, 1, 20);
        var foreignItems = await review.ListResolvedAsync(operatorName, Guid.NewGuid(), null, 1, 20);
        var withoutMfa = await review.ListResolvedAsync(owner, account.PublicId, null, 1, 20);
        var checkout = await CreateCheckout(db, new FakeGateway()).PrepareAsync(1, owner, second.Value.PublicId, Confirm(second.Value));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rejection.Status, Is.True);
            Assert.That(beforeReview.Value.Items.Single(x => x.Order.PublicId == first.Value.PublicId).Voucher.ReviewPending, Is.True);
            Assert.That(afterReview.Value.Items.Single(x => x.Order.PublicId == first.Value.PublicId).Voucher.Approved, Is.False);
            Assert.That(afterReview.Value.Items.Single(x => x.Order.PublicId == first.Value.PublicId).Voucher.ResolutionReason, Is.EqualTo("No se encontró el abono"));
            Assert.That(newEvidence.Status, Is.False);
            Assert.That(newEvidence.Message, Does.Contain("nueva orden"));
            Assert.That(resolvedItems.Value.Items.Single().Reason, Is.EqualTo("No se encontró el abono"));
            Assert.That(resolvedItems.Value.Items.Single().ResolvedBy, Is.EqualTo(operatorName));
            Assert.That(approvedItems.Value.Items, Is.Empty);
            Assert.That(foreignItems.Value.Items, Is.Empty);
            Assert.That(withoutMfa.Status, Is.False);
            Assert.That((await db.Set<TransferVoucher>().SingleAsync()).Approved, Is.False);
            Assert.That(await db.Set<SubscriptionPeriod>().CountAsync(), Is.Zero);
            Assert.That(await db.Audits.CountAsync(x => x.Action == "platform.vouchers.rechazar"), Is.EqualTo(1));
            Assert.That(checkout.Status, Is.True);
        }
    }
}