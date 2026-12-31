using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.WebAPI.Publico.Seguridad;

/// <summary>Autenticación de integradores con <c>X-Api-Key</c>. La clave completa nunca se guarda ni se registra.</summary>
public sealed partial class AutenticacionApiKeyHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AppDbContext db, IHasherClave hasher, ISuscripcionesService suscripciones,
    IControlEmpresaActual empresaActual) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{

    /// <summary>
    /// Define el valor constante Esquema.
    /// </summary>
    public const string Esquema = "ApiKey";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
#pragma warning restore S3776
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var valores) || string.IsNullOrWhiteSpace(valores))
        {
            return AuthenticateResult.NoResult();
        }
        if (valores.Count != 1 || valores[0].Length > 256)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message001);
        }
        var clave = valores.ToString().Trim();
        var partes = clave.Split('_', 4, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length != 4 || partes[0] != "isp" || (partes[1] != "test" && partes[1] != "live") || !PrefijoValido().IsMatch(partes[2]))
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message001);
        }
        var ambiente = partes[1] == "live" ? AmbienteApiKey.Produccion : AmbienteApiKey.Prueba;
        var candidatas = await db.ApiKeys.Where(k => k.Prefijo == partes[2] && k.Ambiente == ambiente && !k.Revocada).ToListAsync(Context.RequestAborted);
        var apiKey = candidatas.FirstOrDefault(k => hasher.Verificar(k.HashClave, clave));
        if (apiKey is null || apiKey.Expira is { } vence && vence <= DateTime.UtcNow)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message002);
        }
        if (apiKey.EmpresaId is not { } empresaId)
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message003);
        }

        // Una clave de prueba nunca debe alcanzar el ambiente de producción de la empresa, ni viceversa.
        var empresa = await db.Empresas.IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.Id == empresaId && e.CuentaId == apiKey.CuentaId)
            .Select(e => new { e.Activo, CuentaActiva = e.Cuenta.Activo, e.Ambiente })
            .FirstOrDefaultAsync(Context.RequestAborted);
        if (empresa is null || !empresa.Activo || !empresa.CuentaActiva
            || (ambiente == AmbienteApiKey.Prueba && empresa.Ambiente != AmbienteSunat.Beta)
            || (ambiente == AmbienteApiKey.Produccion && empresa.Ambiente != AmbienteSunat.Produccion))
        {
            return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message004);
        }

        var permitido = await suscripciones.PuedeUsarApiAsync(empresaId, Context.RequestAborted);
        if (!permitido.Status)
        {
            return AuthenticateResult.Fail(permitido.Message);
        }
        var instanteUso = DateTime.UtcNow;
        var ambienteSunat = ambiente == AmbienteApiKey.Prueba ? AmbienteSunat.Beta : AmbienteSunat.Produccion;
        var vigente = db.ApiKeys.Where(k => k.Id == apiKey.Id && !k.Revocada && k.HashClave == apiKey.HashClave && k.Ambiente == ambiente
            && k.CuentaId == apiKey.CuentaId && k.EmpresaId == empresaId && k.PermiteConsulta == apiKey.PermiteConsulta && k.PermiteEmision == apiKey.PermiteEmision
            && (k.Expira == null || k.Expira > instanteUso) && k.Empresa.Activo && k.Empresa.Cuenta.Activo && k.Empresa.Ambiente == ambienteSunat);
        if (db.Database.IsRelational())
        {
            if (await vigente.ExecuteUpdateAsync(x => x.SetProperty(k => k.UltimoUso, instanteUso), Context.RequestAborted) != 1)
            {
                return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message005);
            }
        }
        else
        {
            if (!await vigente.AnyAsync(Context.RequestAborted))
            {
                return AuthenticateResult.Fail(AppResponseMessages.AccessMessages.Message005);
            }

            apiKey.UltimoUso = instanteUso;
            await db.SaveChangesAsync(Context.RequestAborted);
        }
        empresaActual.Establecer(empresaId);
        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, $"apikey:{apiKey.Id}"), new Claim("empresa", empresaId.ToString())], Esquema);
        if (apiKey.PermiteConsulta)
        {
            identidad.AddClaim(new Claim(PermisosApiPublica.Claim, PermisosApiPublica.Consulta));
        }

        if (apiKey.PermiteEmision)
        {
            identidad.AddClaim(new Claim(PermisosApiPublica.Claim, PermisosApiPublica.Emision));
        }

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[A-Za-z0-9]{6,20}$")] private static partial Regex PrefijoValido();
}