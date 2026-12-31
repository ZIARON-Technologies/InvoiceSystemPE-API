using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica destinos bancarios y auditoría sobre SQL Server.</summary>
[TestFixture]
public sealed class TransferDestinationSqlTests
{
    private sealed class FakeClient : ICurrentClient
    {
        public string Ip { get; } = null;
        public string Browser { get; } = null;
    }

    /// <summary>Dos desactivaciones simultáneas producen una sola auditoría.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Destination_deactivates_one_single_time_and_keeps()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var operatorName = new AppUser { Email = "operador@example.invalid", Names = "Operador", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            db.Add(new PlatformUserPermission { User = operatorName, Code = PlatformPermissions.PaymentsConfigure });
            await db.SaveChangesAsync();
            var recipient = new AppUser { Email = "destinatario@example.invalid", Names = "Destino", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true };
            db.AddRange(recipient, new PlatformUserPermission { UserId = operatorName.Id, Code = PlatformPermissions.PermissionsManage, ExpiresAt = DateTime.UtcNow.AddMinutes(-1) });
            await db.SaveChangesAsync();
            var permissionsRepo = new PlatformPermissionRepository(db);
            var expiredChange = await permissionsRepo.ChangeAsync(operatorName.PublicId, recipient.PublicId, PlatformPermissions.PaymentsResolve, true, null, "Prueba", DateTime.UtcNow.AddMinutes(-5));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(expiredChange, Is.False);
                Assert.That(await db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == recipient.Id), Is.False);
            }

            var bank = new FinancialInstitution { Code = "BANCO-PRUEBA", Name = "Banco de prueba" };
            db.Add(bank);
            await db.SaveChangesAsync();
            var destination = new TransferDestination { FinancialInstitutionId = bank.Id, Entity = "Nombre desactualizado", Holder = "Titular de prueba", Currency = "PEN", AccountNumber = "123456789" };
            AuditLog CreateAudit(string action)
            {
                return new AuditLog { UserId = operatorName.Id, Action = action, Entity = nameof(TransferDestination), EntityId = destination.PublicId.ToString(), Date = DateTime.UtcNow };
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new TransferDestinationRepository(db, new FakeClient()).CreateAsync(destination, CreateAudit("test.create")), Is.True);
                Assert.That((await db.Set<TransferDestination>().AsNoTracking().SingleAsync(x => x.Id == destination.Id)).Entity, Is.EqualTo("Banco de prueba"));
            }
            await using var first = new AppDbContext(options, new CurrentCompany());
            await using var second = new AppDbContext(options, new CurrentCompany());
            var results = await Task.WhenAll(
                new TransferDestinationRepository(first, new FakeClient()).DeactivateAsync(destination.PublicId, CreateAudit("test.deactivate")),
                new TransferDestinationRepository(second, new FakeClient()).DeactivateAsync(destination.PublicId, CreateAudit("test.deactivate"))).WaitAsync(TimeSpan.FromSeconds(30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x), Is.EqualTo(1));
                Assert.That((await db.Set<TransferDestination>().AsNoTracking().SingleAsync(x => x.Id == destination.Id)).Active, Is.False);
                Assert.That(await db.Audits.AsNoTracking().CountAsync(x => x.Action == "test.deactivate"), Is.EqualTo(1));
            }
            var couponsRepo = new CouponRepository(db);
            var coupon = new PromoCoupon { Code = "PROMO-PRUEBA", Percentage = 10, ValidFrom = DateTime.UtcNow.AddDays(-1), ValidUntil = DateTime.UtcNow.AddDays(1) };
            Assert.That(await couponsRepo.CreateAsync(coupon, null, null, CreateAudit("test.coupon.create")), Is.True);
            await using (var aCouponContext = new AppDbContext(options, new CurrentCompany()))
            await using (var bCouponContext = new AppDbContext(options, new CurrentCompany()))
            {
#pragma warning disable S9415
                PromoCoupon NewCoupon() => new() { Code = "SIMULTANEO", Percentage = 10, ValidFrom = DateTime.UtcNow.AddMinutes(-1), ValidUntil = DateTime.UtcNow.AddDays(1) };
#pragma warning restore S9415

                var creations = await Task.WhenAll(
                    new CouponRepository(aCouponContext).CreateAsync(NewCoupon(), null, null, CreateAudit("test.coupon.simultaneo")),
                    new CouponRepository(bCouponContext).CreateAsync(NewCoupon(), null, null, CreateAudit("test.coupon.simultaneo"))).WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(creations.Count(x => x), Is.EqualTo(1));
                    Assert.That(await db.Set<PromoCoupon>().AsNoTracking().CountAsync(x => x.Code == "SIMULTANEO"), Is.EqualTo(1));
                    Assert.That(await db.Audits.AsNoTracking().CountAsync(x => x.Action == "test.coupon.simultaneo"), Is.EqualTo(1));
                }
            }

            await db.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.ExpiresAt, DateTime.UtcNow.AddMinutes(-1)));
            var previousAudit = CreateAudit("test.create");
            previousAudit.Date = DateTime.UtcNow.AddMinutes(-5);
            var destinationWithExpiredPermission = new TransferDestination { FinancialInstitutionId = bank.Id, Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await new TransferDestinationRepository(db, new FakeClient()).CreateAsync(destinationWithExpiredPermission, previousAudit), Is.False);
                Assert.That(await db.Set<TransferDestination>().CountAsync(), Is.EqualTo(1));
            }
            await db.Set<PlatformUserPermission>().Where(x => x.UserId == operatorName.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Active, false));
            var deniedCoupon = new PromoCoupon { Code = "PROMO-DENEGADA", Percentage = 10, ValidFrom = DateTime.UtcNow };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await couponsRepo.CreateAsync(deniedCoupon, null, null, CreateAudit("test.coupon.denied")), Is.False);
                Assert.That(await couponsRepo.DeactivateAsync(coupon.PublicId, CreateAudit("test.coupon.denied")), Is.False);
                Assert.That((await db.Set<PromoCoupon>().AsNoTracking().SingleAsync(x => x.Id == coupon.Id)).Active, Is.True);
                Assert.That(await db.Audits.CountAsync(x => x.Action == "test.coupon.denied"), Is.Zero);
            }
            var entitiesRepo = new FinancialInstitutionRepository(db, new FakeClient());
            var authorizedNotEntity = new FinancialInstitution { Code = "BANCO-DENEGADO", Name = "Entidad denegada" };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await entitiesRepo.CreateAsync(authorizedNotEntity, CreateAudit("test.entity.create")), Is.False);
                Assert.That(await entitiesRepo.UpdateAsync(bank.PublicId, "Nombre denegado", false, CreateAudit("test.entity.update")), Is.False);
                Assert.That((await db.Set<FinancialInstitution>().AsNoTracking().SingleAsync(x => x.Id == bank.Id)).Name, Is.EqualTo("Banco de prueba"));
                Assert.That(await db.Audits.CountAsync(x => x.Action.StartsWith("test.entity.")), Is.Zero);
            }
            var other = new TransferDestination { FinancialInstitutionId = bank.Id, Entity = "Otra entidad", Holder = "Titular", Currency = "PEN", AccountNumber = "123456789" };
            Assert.That(await new TransferDestinationRepository(db, new FakeClient()).CreateAsync(other, CreateAudit("test.create")), Is.False);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}