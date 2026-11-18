using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.WebAPI.Publico.Seguridad;

/// <summary>Autenticación de integradores con <c>X-Api-Key</c>. La clave completa nunca se guarda ni se registra.</summary>
public sealed partial class AutenticacionApiKeyHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AppDbContext db, IHasherClave hasher, ISuscripcionesService suscripciones,
    EmpresaActual empresaActual) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{

    /// <summary>
    /// Define el valor constante Esquema.
    /// </summary>
    public const string Esquema = "ApiKey";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var valores) || string.IsNullOrWhiteSpace(valores))
        {
            return AuthenticateResult.NoResult();
        }
        var clave = valores.ToString().Trim();
        var partes = clave.Split('_', 4, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length != 4 || partes[0] != "isp" || (partes[1] != "test" && partes[1] != "live") || !PrefijoValido().IsMatch(partes[2]))
        {
            return AuthenticateResult.Fail("La API key no tiene un formato válido.");
        }
        var ambiente = partes[1] == "live" ? AmbienteApiKey.Produccion : AmbienteApiKey.Prueba;
        var candidatas = await db.ApiKeys.Where(k => k.Prefijo == partes[2] && k.Ambiente == ambiente && !k.Revocada).ToListAsync(Context.RequestAborted);
        var apiKey = candidatas.FirstOrDefault(k => hasher.Verificar(k.HashClave, clave));
        if (apiKey is null || apiKey.Expira is { } vence && vence <= DateTime.UtcNow)
        {
            return AuthenticateResult.Fail("La API key no es válida o ya venció.");
        }
        if (apiKey.EmpresaId is not { } empresaId)
        {
            return AuthenticateResult.Fail("La API key debe estar limitada a una empresa.");
        }
        var permitido = await suscripciones.PuedeUsarApiAsync(empresaId, Context.RequestAborted);
        if (!permitido.Exito)
        {
            return AuthenticateResult.Fail(permitido.Mensaje);
        }
        apiKey.UltimoUso = DateTime.UtcNow;
        await db.SaveChangesAsync(Context.RequestAborted);
        empresaActual.Establecer(empresaId);
        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, $"apikey:{apiKey.Id}"), new Claim("empresa", empresaId.ToString())], Esquema);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[A-Za-z0-9]{6,20}$")] private static partial Regex PrefijoValido();
}