using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba el filtro de permisos de plataforma y la exigencia de reautenticación con MFA.</summary>
[TestFixture]
public sealed class PermisoPlataformaTests
{
    private sealed class RepositorioFalso(bool permiso) : IRepositorioPermisosPlataforma
    {
        public Task<IReadOnlyList<string>> ListarVigentesAsync(Guid usuarioIdPublico, DateTime ahoraUtc, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<string> permisos = permiso ? [PermisosPlataforma.PagosConsultar] : [];
            return Task.FromResult(permisos);
        }

        public Task<bool> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, DateTime ahoraUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<UsuarioPermisosPlataforma> BuscarPorCorreoAsync(Guid actorId, string correo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<UsuarioPermisosPlataforma>> ListarAsignadosAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> CambiarAsync(Guid actorId, Guid usuarioIdPublico, string codigo, bool activo, DateTime? expiraEl, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>El permiso de plataforma y la marca de MFA son requisitos independientes.</summary>
    [TestCase(true, true, true)]
    [TestCase(false, true, false)]
    [TestCase(true, false, false)]
    public async Task Exige_permiso_vigente_y_reautenticacion_con_mfa(bool permiso, bool mfa, bool autorizado)
    {
        var servicios = new ServiceCollection();
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddSingleton(new OpcionesSeguridadCuenta { MinutosReautenticacion = 5 });
        servicios.AddSingleton<IRepositorioPermisosPlataforma>(new RepositorioFalso(permiso));
        using var proveedor = servicios.BuildServiceProvider();
        var claims = new List<Claim>
        {
            new(ClaimsSesion.Usuario, Guid.NewGuid().ToString()),
            new(ClaimsSesion.Reautenticado, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        if (mfa)
        {
            claims.Add(new Claim(ClaimsSesion.ReautenticadoConMfa, "true"));
        }

        var http = new DefaultHttpContext { RequestServices = proveedor, User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };
        var contexto = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), []);
        await new RequierePermisoPlataformaAttribute(PermisosPlataforma.PagosConsultar).OnAuthorizationAsync(contexto);

        Assert.That(contexto.Result is null, Is.EqualTo(autorizado));
    }
}