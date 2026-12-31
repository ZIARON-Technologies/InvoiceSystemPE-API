using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica la serialización de cambios de seguridad por usuario en SQL Server.</summary>
[TestFixture]
public sealed class UserLockSqlTests
{
    /// <summary>Dos renovaciones HTTP del mismo token no crean sesiones paralelas.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Renewal_http_concurrent_detects_reuse()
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
                builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "1000");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(o => o.UseSqlServer(text));
                });
            });
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
            const string email = "rotacion@example.invalid";
            const string password = "ClaveTemporal2027";
            var record = await client.PostAsJsonAsync("/api/auth/sign-up", new { names = "Ana", paternalSurname = "Prueba", maternalSurname = "Prueba", email, password });
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            var start = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password });
            Assert.That(start.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var cookie = start.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

            async Task<HttpStatusCode> RenewAsync()
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/renew");
                request.Headers.Add("Cookie", cookie);
                using var response = await client.SendAsync(request);
                return response.StatusCode;
            }

            var results = await Task.WhenAll(RenewAsync(), RenewAsync()).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x == HttpStatusCode.OK), Is.EqualTo(1));
                Assert.That(results.Count(x => x == HttpStatusCode.Unauthorized), Is.EqualTo(1));
            }
            var user = await db.Users.SingleAsync(x => x.Email == email);
            Assert.That(await db.RefreshTokens.CountAsync(x => x.UserId == user.Id && x.RevokedAt == null), Is.Zero);

            var newStart = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password });
            Assert.That(newStart.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            cookie = newStart.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
            async Task<HttpStatusCode> CloseAsync()
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
                request.Headers.Add("Cookie", cookie);
                using var response = await client.SendAsync(request);
                return response.StatusCode;
            }

            var renewalYClosing = await Task.WhenAll(CloseAsync(), RenewAsync()).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(renewalYClosing[0], Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await db.RefreshTokens.CountAsync(x => x.UserId == user.Id && x.RevokedAt == null), Is.Zero);
            }

            var link = SingleUseTokens.Generate();
            user.PasswordRecoveryTokenHash = SingleUseTokens.Hash(link);
            user.PasswordRecoveryTokenExpiresAt = DateTime.UtcNow.AddMinutes(10);
            await db.SaveChangesAsync();
            async Task<HttpStatusCode> ResetAsync(string newPassword)
            {
                using var response = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = link, newPassword });
                return response.StatusCode;
            }

            var changes = await Task.WhenAll(ResetAsync("PrimeraClave2027"), ResetAsync("SegundaClave2027")).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changes.Count(x => x == HttpStatusCode.NoContent), Is.EqualTo(1));
                Assert.That(changes.Count(x => x == HttpStatusCode.BadRequest), Is.EqualTo(1));
            }
            var hashFinal = await db.Users.AsNoTracking().Where(x => x.Id == user.Id).Select(x => x.PasswordHash).SingleAsync();
            using var scope = factory.Services.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var finalPassword = changes[0] == HttpStatusCode.NoContent ? "PrimeraClave2027" : "SegundaClave2027";
            Assert.That(hasher.Verify(hashFinal, finalPassword), Is.True);

            user.MfaEnabled = true;
            var codes = RecoveryCodes.Generate(2);
            db.MfaRecoveryCodes.AddRange(codes.Select(code => new MfaRecoveryCode { UserId = user.Id, CodeHash = RecoveryCodes.Hash(code) }));
            await db.SaveChangesAsync();
            using var mfaStart = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = finalPassword });
            Assert.That(mfaStart.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            var body = await mfaStart.Content.ReadFromJsonAsync<JsonElement>();
            var data = body.TryGetProperty("value", out var value) ? value : body;
            var challenge = data.GetProperty("challenge").GetGuid();
            async Task<HttpStatusCode> CompleteMfaAsync(string code)
            {
                using var response = await client.PostAsJsonAsync("/api/auth/second-factor", new { challenge, code });
                return response.StatusCode;
            }

            var mfaResponses = await Task.WhenAll(codes.Select(CompleteMfaAsync)).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(mfaResponses.Count(x => x == HttpStatusCode.OK), Is.EqualTo(1));
                Assert.That(mfaResponses.Count(x => x == HttpStatusCode.Unauthorized), Is.EqualTo(1));
                Assert.That(await db.MfaRecoveryCodes.CountAsync(x => x.UserId == user.Id && x.UsedAt != null), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Un intervalo TOTP solo se consume una vez aun con peticiones simultáneas.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Interval_totp_concurrent_consume_one_single_time()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var user = new AppUser { Email = "totp@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true, MfaEnabled = true, ProtectedTotpSecret = "fake-secret" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            async Task<bool> ConsumeAsync()
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                var record = await context.Users.SingleAsync(x => x.Id == user.Id);
                return await new UserRepository(context).ConsumeTotpIntervalAsync(record, 12345);
            }

            var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumeAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(x => x), Is.EqualTo(1));
                Assert.That((await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id)).LastAcceptedTotpInterval, Is.EqualTo(12345));
            }

            db.MfaRecoveryCodes.Add(new MfaRecoveryCode { UserId = user.Id, CodeHash = "fake-hash" });
            await db.SaveChangesAsync();
            async Task<bool> ConsumeRecoveryAsync()
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                return await new AccountSecurityRepository(context).ConsumeRecoveryCodeAsync(user.Id, "fake-hash", DateTime.UtcNow);
            }

            var recoveries = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumeRecoveryAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(recoveries.Count(x => x), Is.EqualTo(1));

            var now = DateTime.UtcNow;
            var challenge = new MfaChallenge { UserId = user.Id, Expires = now.AddMinutes(5) };
            var failureChallenge = new MfaChallenge { UserId = user.Id, Expires = now.AddMinutes(5) };
            db.MfaChallenges.AddRange(challenge, failureChallenge);
            await db.SaveChangesAsync();
            async Task<bool> ConsumeChallengeAsync(int id, bool failure)
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                var current = await context.MfaChallenges.SingleAsync(x => x.Id == id);
                var repo = new AccountSecurityRepository(context);
                return failure ? await repo.RegisterChallengeFailureAsync(current, now, 3) : await repo.ConsumeChallengeAsync(current, now, 3);
            }

            var usages = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumeChallengeAsync(challenge.Id, false))).WaitAsync(TimeSpan.FromSeconds(20));
            var failures = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumeChallengeAsync(failureChallenge.Id, true))).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(usages.Count(x => x), Is.EqualTo(1));
                Assert.That(failures.Count(x => x), Is.EqualTo(3));
            }
            var failuresFinal = await db.MfaChallenges.AsNoTracking().SingleAsync(x => x.Id == failureChallenge.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(failuresFinal.Attempts, Is.EqualTo(3));
                Assert.That(failuresFinal.ConsumedAt, Is.Not.Null);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Los intentos simultáneos no sobrescriben los incrementos de otros procesos.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Attempts_simultaneous_not_lose_increments()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var user = new AppUser { Email = "bloqueo@example.invalid", Names = "Usuario", PaternalSurname = "Prueba", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            async Task IncrementAsync()
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                var record = await context.Users.SingleAsync(x => x.Id == user.Id);
                var repository = new UserRepository(context);
                await repository.RunWithLockAsync(record, async () =>
                {
                    record.FailedAttempts++;
                    await context.SaveChangesAsync();
                    return true;
                });
            }

            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => IncrementAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            var final = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
            Assert.That(final.FailedAttempts, Is.EqualTo(5));

            user.PasswordRecoveryTokenHash = "fake-hash";
            user.PasswordRecoveryTokenExpiresAt = DateTime.UtcNow.AddMinutes(5);
            await db.SaveChangesAsync();
            async Task<bool> ConsumeLinkAsync()
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                var record = await context.Users.SingleAsync(x => x.Id == user.Id);
                return await new UserRepository(context).RunWithLockAsync(record, async () =>
                {
                    if (record.PasswordRecoveryTokenHash != "fake-hash")
                    {
                        return false;
                    }

                    record.PasswordRecoveryTokenHash = null;
                    await context.SaveChangesAsync();
                    return true;
                });
            }

            var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConsumeLinkAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.That(results.Count(x => x), Is.EqualTo(1));

            var refresh = new RefreshToken { UserId = user.Id, Session = Guid.NewGuid(), HashToken = new string('a', 64), Expires = DateTime.UtcNow.AddMinutes(10) };
            db.RefreshTokens.Add(refresh);
            await db.SaveChangesAsync();
            async Task<bool> RotateAsync()
            {
                await using var context = new AppDbContext(options, new CurrentCompany());
                var repo = new UserRepository(context);
                var token = await repo.GetTokenAsync(refresh.HashToken);
                return await repo.RunWithLockAsync(token.User, async () =>
                {
                    await repo.ReloadTokenAsync(token);
                    if (token.RevokedAt is not null)
                    {
                        return false;
                    }

                    token.Revoke(DateTime.UtcNow, InvoiceSystemPE.Common.Enums.RevocationReason.Renewal);
                    context.RefreshTokens.Add(new RefreshToken { UserId = user.Id, Session = token.Session, HashToken = Guid.NewGuid().ToString("N").PadRight(64, '0'), Expires = token.Expires });
                    await context.SaveChangesAsync();
                    return true;
                });
            }

            var rotations = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RotateAsync())).WaitAsync(TimeSpan.FromSeconds(20));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rotations.Count(x => x), Is.EqualTo(1));
                Assert.That(await db.RefreshTokens.CountAsync(x => x.Session == refresh.Session && x.RevokedAt == null), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}