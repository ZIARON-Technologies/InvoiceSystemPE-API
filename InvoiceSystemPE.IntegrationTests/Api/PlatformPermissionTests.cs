using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba el filtro de permisos de plataforma y la exigencia de reautenticación con MFA.</summary>
[TestFixture]
public sealed class PlatformPermissionTests
{
    private sealed class FakeRepository(bool permission) : IPlatformPermissionRepository
    {
        public Task<IReadOnlyList<string>> ListCurrentAsync(Guid userPublicId, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<string> permissions = permission ? [PlatformPermissions.PaymentsQuery] : [];
            return Task.FromResult(permissions);
        }

        public Task<bool> InitializeAsync(Guid userPublicId, string ticket, string operatorName, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<PlatformPermissionUser> SearchByEmailAsync(Guid actorId, string email, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<PlatformPermissionUser>> ListAssignedAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> ChangeAsync(Guid actorId, Guid userPublicId, string code, bool active, DateTime? expiresAt, string reason, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>El permiso de plataforma y la marca de MFA son requisitos independientes.</summary>
    [TestCase(true, true, true)]
    [TestCase(false, true, false)]
    [TestCase(true, false, false)]
    public async Task Requires_permission_current_and_reauthentication_with_mfa(bool permission, bool mfa, bool authorized)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new AccountSecurityOptions { ReauthenticationMinutes = 5 });
        services.AddSingleton<IPlatformPermissionRepository>(new FakeRepository(permission));
        using var provider = services.BuildServiceProvider();
        var claims = new List<Claim>
        {
            new(SessionClaims.User, Guid.NewGuid().ToString()),
            new(SessionClaims.Reauthenticated, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        if (mfa)
        {
            claims.Add(new Claim(SessionClaims.ReauthenticatedWithMfa, "true"));
        }

        var http = new DefaultHttpContext { RequestServices = provider, User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), []);
        await new RequiresPlatformPermissionAttribute(PlatformPermissions.PaymentsQuery).OnAuthorizationAsync(context);

        Assert.That(context.Result is null, Is.EqualTo(authorized));
    }
}