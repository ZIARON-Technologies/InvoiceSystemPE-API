using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Authentication;

/// <summary>Arma los servicios de autenticación con dobles, para no repetir sus dependencias en cada prueba.</summary>
internal static class TestFactory
{
    /// <summary>Avisos de seguridad sobre una auditoría y un correo en memoria.</summary>
    public static SecurityNotifier Notices(IAuditLog audit, IEmailService email)
    {
        return new SecurityNotifier(audit, email, new FakeClient(), NullLogger<SecurityNotifier>.Instance);
    }

    /// <summary>Servicio de autenticación con dobles.</summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    public static AuthenticationService Authentication(
        InMemoryRepository repo,
        ITokenIssuer issuer,
        FakeEmail email,
        InMemorySecurity security,
        EmailOptions emailOptions,
        MfaOptions mfaOptions,
        AccountSecurityOptions accountSecurity,
        UserSessionOptions sessionOptions,
        TimeProvider clock,
        IAuditLog audit = null,
        IVerificationService verification = null,
        TestOptions testOptions = null,
        ISubscriptionRepository plans = null)
    {
        return new AuthenticationService(repo, new FakeHasher(), issuer, email, Notices(audit ?? new InMemoryAudit(), email),
            verification ?? new FakeVerification(), security, new FakeProtector(), emailOptions, mfaOptions, accountSecurity,
            sessionOptions, testOptions ?? new TestOptions { PlanCode = "TRIAL", DurationDays = 30 }, plans ?? new InMemoryTestPlans(), new SeedPermissionCatalog(), new PasswordHistoryService(repo, new FakeHasher()), clock, NullLogger<AuthenticationService>.Instance);
    }

    /// <summary>Servicio de seguridad de la cuenta con dobles.</summary>
    public static AccountSecurityService AccountSecurity(
        InMemoryRepository repo,
        InMemorySecurity security,
        FakeEmail email,
        MfaOptions mfaOptions,
        TimeProvider clock,
        IAuditLog audit = null,
        IVerificationService verification = null)
    {
        var record = audit ?? new InMemoryAudit();
        return new AccountSecurityService(repo, security, new FakeHasher(), new FakeProtector(), email, verification ?? new FakeVerification(),
            new FakeQr(), Notices(record, email), record, mfaOptions, clock, NullLogger<AccountSecurityService>.Instance);
    }
}