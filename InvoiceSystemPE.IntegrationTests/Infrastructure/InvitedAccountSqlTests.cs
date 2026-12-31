using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Application.MyProfile;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using InvoiceSystemPE.IntegrationTests.TestDoubles;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica la creación de cuenta propia para usuarios invitados.</summary>
[TestFixture]
public sealed class InvitedAccountSqlTests
{
    /// <summary>Dos solicitudes simultáneas crean una sola cuenta de prueba y una empresa por RUC.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task First_account_invited_creates_one_time_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            if (!await db.Ubigeos.AnyAsync(x => x.Code == "150122"))
            {
                db.Ubigeos.Add(new Ubigeo { Code = "150122", Department = "LIMA", Province = "LIMA", District = "MIRAFLORES" });
            }

            var user = new AppUser { Email = "invitado@example.invalid", Names = "Persona", PaternalSurname = "Invitada", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(text));
                });
            });
            using var first = factory.Services.CreateScope();
            using var second = factory.Services.CreateScope();
            var data = new CompanyData("20131312955", "Empresa propia", null, "Av. Prueba 123", null, "150122", null, null);

            var results = await Task.WhenAll(first.ServiceProvider.GetRequiredService<ICompanyService>().RegisterAsync(user.PublicId, data), second.ServiceProvider.GetRequiredService<ICompanyService>().RegisterAsync(user.PublicId, data)).WaitAsync(TimeSpan.FromSeconds(30));

            Assert.That(results.Count(x => x.Status), Is.EqualTo(1));
            var accounts = await db.Accounts.AsNoTracking().Where(x => x.Users.Any(u => u.UserId == user.Id && u.IsOwner)).ToListAsync();
            Assert.That(accounts, Has.Count.EqualTo(1));
            var test = await db.Subscriptions.AsNoTracking().SingleAsync(x => x.AccountId == accounts[0].Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(test.Status, Is.EqualTo(SubscriptionStatus.Test));
                Assert.That(test.DocumentTestLimit, Is.GreaterThan(0));
                Assert.That(await db.Companies.IgnoreQueryFilters().CountAsync(x => x.AccountId == accounts[0].Id), Is.EqualTo(1));
            }

            var createdCompany = await db.Companies.IgnoreQueryFilters().SingleAsync(x => x.AccountId == accounts[0].Id);
            using (var property = factory.Services.CreateScope())
            {
                property.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var repository = property.ServiceProvider.GetRequiredService<ICompanyRepository>();
                Assert.That(await repository.IsOwnerAsync(createdCompany.Id, user.PublicId), Is.True);
                await db.Users.Where(x => x.Id == user.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, false));
                Assert.That(await repository.IsOwnerAsync(createdCompany.Id, user.PublicId), Is.False);
                await db.Users.Where(x => x.Id == user.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, true));
                await db.Companies.IgnoreQueryFilters().Where(x => x.Id == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, false));
                Assert.That(await repository.IsOwnerAsync(createdCompany.Id, user.PublicId), Is.False);
                await db.Companies.IgnoreQueryFilters().Where(x => x.Id == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, true));
                await db.Accounts.Where(x => x.Id == accounts[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Active, false));
                Assert.That(await repository.IsOwnerAsync(createdCompany.Id, user.PublicId), Is.False);
                await db.Accounts.Where(x => x.Id == accounts[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Active, true));
            }

            await db.Subscriptions.Where(x => x.Id == test.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.DocumentTestLimit, 1));
            var firstCurrentCompany = new CurrentCompany();
            var secondCurrentCompany = new CurrentCompany();
            firstCurrentCompany.Set(createdCompany.Id);
            secondCurrentCompany.Set(createdCompany.Id);
            await using (var firstContext = new AppDbContext(options, firstCurrentCompany))
            await using (var secondContext = new AppDbContext(options, secondCurrentCompany))
            {
                var repoFirst = new DocumentRepository(firstContext);
                var repoSecond = new DocumentRepository(secondContext);
                await using var firstTransaction = await repoFirst.StartTransactionAsync();
                await repoFirst.BlockAccountAsync(accounts[0].Id);
                firstContext.DespatchAdvices.Add(new DespatchAdvice { CompanyId = createdCompany.Id, Type = DespatchAdviceType.Sender, Series = "T001", Number = 1, IssueDate = DateTime.UtcNow, TransferStartDate = DateTime.UtcNow, TransferReason = "01", TransportMode = "02", RecipientDocumentType = "6", RecipientDocumentNumber = "20131312955", RecipientName = "Destinatario", DepartureAddress = "Partida", DepartureUbigeo = "150122", ArrivalAddress = "Llegada", ArrivalUbigeo = "150122", WeightUnit = "KGM" });
                await firstContext.SaveChangesAsync();
                async Task<bool> QueryQuotaAsync()
                {
                    await using var transaction = await repoSecond.StartTransactionAsync();
                    await repoSecond.BlockAccountAsync(accounts[0].Id);
                    var service = new SubscriptionService(new SubscriptionRepository(secondContext), new SecurityRepository(secondContext), new FixedRequestLanguage(), TimeProvider.System);
                    var allowed = await service.CanIssueAsync(createdCompany.Id);
                    await transaction.ConfirmAsync();

                    return allowed.Status;
                }

                var query = QueryQuotaAsync();
                await Task.Delay(150);
                Assert.That(query.IsCompleted, Is.False);
                await firstTransaction.ConfirmAsync();
                Assert.That(await query.WaitAsync(TimeSpan.FromSeconds(20)), Is.False);
            }

            await db.DespatchAdvices.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id).ExecuteDeleteAsync();
            await db.Subscriptions.Where(x => x.Id == test.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.DocumentTestLimit, test.DocumentTestLimit));
            using (var planScope = factory.Services.CreateScope())
            {
                planScope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var planService = planScope.ServiceProvider.GetRequiredService<ISubscriptionService>();
                Assert.That((await planService.CanIssueAsync(createdCompany.Id)).Status, Is.True);
                await db.Subscriptions.Where(x => x.Id == test.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Status, SubscriptionStatus.Suspended));
                Assert.That((await planService.CanIssueAsync(createdCompany.Id)).Status, Is.False);
                await db.Subscriptions.Where(x => x.Id == test.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Status, SubscriptionStatus.Test));
                Assert.That((await planService.CanIssueAsync(createdCompany.Id)).Status, Is.True);
            }

            var role = await db.Roles.AsNoTracking().FirstAsync(x => x.AccountId == accounts[0].Id && x.IsAdmin);
            var profileData = new AccessRoleData("Perfil de prueba", "Perfil temporal", [InvoiceSystemPE.Common.Security.Permissions.SecurityManage]);
            using (var roles = factory.Services.CreateScope())
            {
                roles.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var service = roles.ServiceProvider.GetRequiredService<ISecurityService>();
                var created = await service.CreateRoleAsync(createdCompany.Id, user.PublicId, profileData);
                Assert.That(created.Status, Is.True, created.Message);
                await using var lockItem = new AppDbContext(options, new CurrentCompany());
                await using var transaction = await lockItem.Database.BeginTransactionAsync();
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accounts[0].Id}").SingleAsync();
                var change = service.UpdateRoleAsync(createdCompany.Id, user.PublicId, created.Value.PublicId, profileData with { Name = "Perfil cambiado" });
                await Task.Delay(150);
                Assert.That(change.IsCompleted, Is.False);
                await lockItem.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, false));
                await transaction.CommitAsync();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That((await change.WaitAsync(TimeSpan.FromSeconds(20))).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                    Assert.That((await service.DeleteRoleAsync(createdCompany.Id, user.PublicId, created.Value.PublicId)).FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                    Assert.That(await db.Roles.AsNoTracking().AnyAsync(x => x.PublicId == created.Value.PublicId && x.Name == profileData.Name), Is.True);
                }
                await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, true));
                Assert.That((await service.DeleteRoleAsync(createdCompany.Id, user.PublicId, created.Value.PublicId)).Status, Is.True);
            }

            using (var scopeSecurity = factory.Services.CreateScope())
            {
                scopeSecurity.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var security = scopeSecurity.ServiceProvider.GetRequiredService<ISecurityService>();
                await using var lockItem = new AppDbContext(options, new CurrentCompany());
                await using var transaction = await lockItem.Database.BeginTransactionAsync();
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accounts[0].Id}").SingleAsync();
                var accessData = new NewAccessData("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", role.PublicId);
                var request = security.AddUserAsync(createdCompany.Id, user.PublicId, accessData);
                await Task.Delay(150);
                Assert.That(request.IsCompleted, Is.False);
                await lockItem.Companies.IgnoreQueryFilters().Where(x => x.Id == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, false));
                await transaction.CommitAsync();
                var accessResult = await request.WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(accessResult.Status, Is.False);
                    Assert.That(accessResult.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.NotFound));
                    Assert.That(await db.Users.AsNoTracking().AnyAsync(x => x.Email == accessData.Email), Is.False);
                }
            }

            // Se restablece solo el dato de la base temporal para probar la cuenta inactiva.
            await db.Companies.IgnoreQueryFilters().Where(x => x.Id == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Active, true));
            using (var scopePermissions = factory.Services.CreateScope())
            {
                scopePermissions.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var security = scopePermissions.ServiceProvider.GetRequiredService<ISecurityService>();
                await using var lockItem = new AppDbContext(options, new CurrentCompany());
                await using var transaction = await lockItem.Database.BeginTransactionAsync();
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accounts[0].Id}").SingleAsync();
                var accessData = new NewAccessData("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", role.PublicId);
                var request = security.AddUserAsync(createdCompany.Id, user.PublicId, accessData);
                await Task.Delay(150);
                Assert.That(request.IsCompleted, Is.False);
                await lockItem.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, false));
                await transaction.CommitAsync();
                var withoutPermission = await request.WaitAsync(TimeSpan.FromSeconds(20));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(withoutPermission.Status, Is.False);
                    Assert.That(withoutPermission.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                    Assert.That(await db.Users.AsNoTracking().AnyAsync(x => x.Email == accessData.Email), Is.False);
                }
            }

            await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, true));
            using (var control = factory.Services.CreateScope())
            {
                control.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var accessData = new NewAccessData("nuevo-invitado@example.invalid", "Nuevo", "Invitado", "Prueba", role.PublicId);
                var result = await control.ServiceProvider.GetRequiredService<ISecurityService>().AddUserAsync(createdCompany.Id, user.PublicId, accessData);
                Assert.That(result.Status, Is.True, result.Message);
            }

            var adminSecond = await db.Users.AsNoTracking().SingleAsync(x => x.Email == "nuevo-invitado@example.invalid");
            var foreignAccount = new Account { Name = "Cuenta ajena", ContactEmail = "ajena@example.invalid" };
            var foreignRole = new Role { Account = foreignAccount, Name = "Perfil ajeno" };
            var foreignCompany = new Company { Account = foreignAccount, Ruc = "20601030013", LegalName = "Empresa ajena", Address = "Av. Prueba 123", Ubigeo = "150122", Department = "LIMA", Province = "LIMA", District = "MIRAFLORES" };
            var foreignHistoricalAccess = new CompanyUser { Company = foreignCompany, Role = foreignRole, UserId = adminSecond.Id, Active = false, VoidedAt = DateTime.UtcNow };
            db.Add(foreignHistoricalAccess);
            await db.SaveChangesAsync();
            using (var scope = factory.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var attempt = await scope.ServiceProvider.GetRequiredService<ISecurityService>().ResetAccessAsync(createdCompany.Id, user.PublicId, adminSecond.PublicId);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(attempt.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                    Assert.That(await db.Users.AsNoTracking().Where(x => x.Id == adminSecond.Id).Select(x => x.PasswordHash).SingleAsync(), Is.EqualTo(adminSecond.PasswordHash));
                }
            }

            // Se elimina únicamente el vínculo de la base temporal para probar los casos sin otras cuentas.
            db.Remove(foreignHistoricalAccess);
            await db.SaveChangesAsync();
            using (var roles = factory.Services.CreateScope())
            {
                roles.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var service = roles.ServiceProvider.GetRequiredService<ISecurityService>();
                var created = await service.CreateRoleAsync(createdCompany.Id, user.PublicId, profileData);
                Assert.That(created.Status, Is.True, created.Message);
                var historicalRole = await db.Roles.AsNoTracking().SingleAsync(x => x.PublicId == created.Value.PublicId);
                await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.RoleId, historicalRole.Id).SetProperty(a => a.Active, false).SetProperty(a => a.VoidedAt, DateTime.UtcNow));
                var deletion = await service.DeleteRoleAsync(createdCompany.Id, user.PublicId, created.Value.PublicId);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(deletion.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Conflict));
                    Assert.That(await db.UserCompanies.IgnoreQueryFilters().AnyAsync(x => x.CompanyId == createdCompany.Id && x.UserId == adminSecond.Id && x.RoleId == historicalRole.Id && x.VoidedAt != null), Is.True);
                }
                await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.RoleId, role.Id).SetProperty(a => a.Active, true).SetProperty(a => a.VoidedAt, (DateTime?)null));
            }

            var previousCode = new VerificationCode { UserId = adminSecond.Id, Purpose = VerificationCodePurpose.PasswordRecovery, CodeHash = "fake-hash", CreatedAt = DateTime.UtcNow, Expires = DateTime.UtcNow.AddMinutes(10) };
            db.VerificationCodes.Add(previousCode);
            var previousChallenge = new MfaChallenge { UserId = adminSecond.Id, Expires = DateTime.UtcNow.AddMinutes(10) };
            db.MfaChallenges.Add(previousChallenge);
            await db.SaveChangesAsync();
            using (var reset = factory.Services.CreateScope())
            {
                reset.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                await using var lockItem = new AppDbContext(options, new CurrentCompany());
                await using var transaction = await lockItem.Database.BeginTransactionAsync();
                await lockItem.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accounts[0].Id}").SingleAsync();
                var request = reset.ServiceProvider.GetRequiredService<ISecurityService>().ResetAccessAsync(createdCompany.Id, user.PublicId, adminSecond.PublicId);
                await Task.Delay(150);
                Assert.That(request.IsCompleted, Is.False);
                await lockItem.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, false));
                await transaction.CommitAsync();
                var rejected = await request.WaitAsync(TimeSpan.FromSeconds(20));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(rejected.Status, Is.False);
                    Assert.That(rejected.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                    Assert.That(await db.Users.AsNoTracking().Where(x => x.Id == adminSecond.Id).Select(x => x.PasswordHash).SingleAsync(), Is.EqualTo(adminSecond.PasswordHash));
                    Assert.That(await db.VerificationCodes.AsNoTracking().Where(x => x.Id == previousCode.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Null);
                    Assert.That(await db.MfaChallenges.AsNoTracking().Where(x => x.Id == previousChallenge.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Null);
                }
            }

            await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id && x.UserId == user.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, true));
            using (var reset = factory.Services.CreateScope())
            {
                reset.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var accepted = await reset.ServiceProvider.GetRequiredService<ISecurityService>().ResetAccessAsync(createdCompany.Id, user.PublicId, adminSecond.PublicId);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(accepted.Status, Is.True, accepted.Message);
                    Assert.That(await db.Users.AsNoTracking().Where(x => x.Id == adminSecond.Id).Select(x => x.PasswordHash).SingleAsync(), Is.Not.EqualTo(adminSecond.PasswordHash));
                    Assert.That(await db.VerificationCodes.AsNoTracking().Where(x => x.Id == previousCode.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.MfaChallenges.AsNoTracking().Where(x => x.Id == previousChallenge.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                }
            }

            var supportCode = new VerificationCode { UserId = adminSecond.Id, Purpose = VerificationCodePurpose.PasswordRecovery, CodeHash = "fake-hash", CreatedAt = DateTime.UtcNow, Expires = DateTime.UtcNow.AddMinutes(10) };
            db.VerificationCodes.Add(supportCode);
            var supportChallenge = new MfaChallenge { UserId = adminSecond.Id, Expires = DateTime.UtcNow.AddMinutes(10) };
            db.MfaChallenges.Add(supportChallenge);
            await db.SaveChangesAsync();
            using (var support = factory.Services.CreateScope())
            {
                var result = await support.ServiceProvider.GetRequiredService<IAccountSupportService>().ResetAccessAsync(adminSecond.Email, "TICKET-PRUEBA");
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(result.Status, Is.True, result.Message);
                    Assert.That(await db.VerificationCodes.AsNoTracking().Where(x => x.Id == supportCode.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.MfaChallenges.AsNoTracking().Where(x => x.Id == supportChallenge.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                }

                var roleCode = new VerificationCode { UserId = adminSecond.Id, Purpose = VerificationCodePurpose.PasswordRecovery, CodeHash = "fake-hash", CreatedAt = DateTime.UtcNow, Expires = DateTime.UtcNow.AddMinutes(10) };
                var roleChallenge = new MfaChallenge { UserId = adminSecond.Id, Expires = DateTime.UtcNow.AddMinutes(10) };
                db.VerificationCodes.Add(roleCode);
                db.MfaChallenges.Add(roleChallenge);
                await db.SaveChangesAsync();
                await db.Users.Where(x => x.Id == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.PasswordRecoveryTokenHash, "fake-hash").SetProperty(u => u.PasswordRecoveryTokenExpiresAt, DateTime.UtcNow.AddMinutes(10)));
                using var scopeRole = factory.Services.CreateScope();
                var change = await scopeRole.ServiceProvider.GetRequiredService<IMyProfileService>().ChangePasswordAsync(adminSecond.PublicId, new PasswordChange(result.Value.TemporaryPassword, "ClaveNuevaPrueba2026!"), null);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(change.Status, Is.True, change.Message);
                    Assert.That(await db.VerificationCodes.AsNoTracking().Where(x => x.Id == roleCode.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.MfaChallenges.AsNoTracking().Where(x => x.Id == roleChallenge.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.Users.AsNoTracking().Where(x => x.Id == adminSecond.Id).Select(x => x.PasswordRecoveryTokenHash).SingleAsync(), Is.Null);
                }
            }

            var mfaCodes = RecoveryCodes.Generate(2);
            await db.Users.Where(x => x.Id == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.MfaEnabled, true));
            db.MfaRecoveryCodes.AddRange(mfaCodes.Select(c => new MfaRecoveryCode { UserId = adminSecond.Id, CodeHash = RecoveryCodes.Hash(c) }));
            var deactivationChallenge = new MfaChallenge { UserId = adminSecond.Id, Expires = DateTime.UtcNow.AddMinutes(10) };
            db.MfaChallenges.Add(deactivationChallenge);
            await db.SaveChangesAsync();
            using (var mfaFirst = factory.Services.CreateScope())
            using (var mfaSecond = factory.Services.CreateScope())
            {
                var deactivations = await Task.WhenAll(
                    mfaFirst.ServiceProvider.GetRequiredService<IAccountSecurityService>().DeactivateAsync(adminSecond.PublicId, new RequestDeactivateMfa("ClaveNuevaPrueba2026!", mfaCodes[0])),
                    mfaSecond.ServiceProvider.GetRequiredService<IAccountSecurityService>().DeactivateAsync(adminSecond.PublicId, new RequestDeactivateMfa("ClaveNuevaPrueba2026!", mfaCodes[1]))).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(deactivations.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.MfaChallenges.AsNoTracking().Where(x => x.Id == deactivationChallenge.Id).Select(x => x.ConsumedAt).SingleAsync(), Is.Not.Null);
                    Assert.That(await db.MfaRecoveryCodes.AsNoTracking().AnyAsync(x => x.UserId == adminSecond.Id), Is.False);
                }
            }

            using (var oneAdmin = factory.Services.CreateScope())
            using (var twoAdmin = factory.Services.CreateScope())
            {
                oneAdmin.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                twoAdmin.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var withdrawals = await Task.WhenAll(
                    oneAdmin.ServiceProvider.GetRequiredService<ISecurityService>().RemoveAccessAsync(createdCompany.Id, user.PublicId, adminSecond.PublicId),
                    twoAdmin.ServiceProvider.GetRequiredService<ISecurityService>().RemoveAccessAsync(createdCompany.Id, adminSecond.PublicId, user.PublicId)).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(withdrawals.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.UserCompanies.IgnoreQueryFilters().CountAsync(x => x.CompanyId == createdCompany.Id && x.Active && x.VoidedAt == null && x.User.Active && x.Role.IsAdmin), Is.EqualTo(1));
                }
            }

            await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, true).SetProperty(a => a.VoidedAt, (DateTime?)null));
            using (var oneAdmin = factory.Services.CreateScope())
            using (var twoAdmin = factory.Services.CreateScope())
            {
                oneAdmin.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                twoAdmin.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var outputs = await Task.WhenAll(
                    oneAdmin.ServiceProvider.GetRequiredService<ICompanyService>().ExitAsync(createdCompany.Id, user.PublicId),
                    twoAdmin.ServiceProvider.GetRequiredService<ICompanyService>().ExitAsync(createdCompany.Id, adminSecond.PublicId)).WaitAsync(TimeSpan.FromSeconds(30));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(outputs.Count(x => x.Status), Is.EqualTo(1));
                    Assert.That(await db.UserCompanies.IgnoreQueryFilters().CountAsync(x => x.CompanyId == createdCompany.Id && x.Active && x.VoidedAt == null && x.User.Active && x.Role.IsAdmin), Is.EqualTo(1));
                }
            }

            // Un administrador con usuario inactivo no debe contar como alternativa de acceso.
            await db.UserCompanies.IgnoreQueryFilters().Where(x => x.CompanyId == createdCompany.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.Active, true).SetProperty(a => a.VoidedAt, (DateTime?)null));
            await db.Users.Where(x => x.Id == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, false));
            using (var adminLast = factory.Services.CreateScope())
            {
                adminLast.ServiceProvider.GetRequiredService<ICurrentCompanyControl>().Set(createdCompany.Id);
                var output = await adminLast.ServiceProvider.GetRequiredService<ICompanyService>().ExitAsync(createdCompany.Id, user.PublicId);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(output.Status, Is.False);
                    Assert.That(output.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Conflict));
                }
            }

            await db.Users.Where(x => x.Id == adminSecond.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Active, true));

            // El servicio conserva la cuenta cargada; el cambio externo debe revalidarse en SQL.
            await db.Accounts.Where(x => x.Id == accounts[0].Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Active, false));
            Assert.That(first.ServiceProvider.GetRequiredService<AppDbContext>().Accounts.Local.Single(x => x.Id == accounts[0].Id).Active, Is.True);
            var secondCompany = data with { Ruc = "20601030013", LegalName = "Otra empresa" };
            var attemptWithInactiveAccount = await first.ServiceProvider.GetRequiredService<ICompanyService>().RegisterAsync(user.PublicId, secondCompany);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(attemptWithInactiveAccount.Status, Is.False);
                Assert.That(attemptWithInactiveAccount.FailureType, Is.EqualTo(InvoiceSystemPE.Application.Shared.ErrorType.Forbidden));
                Assert.That(await db.Companies.IgnoreQueryFilters().CountAsync(x => x.AccountId == accounts[0].Id), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}