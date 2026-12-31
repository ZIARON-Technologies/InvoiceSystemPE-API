using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Emite tokens de acceso JWT firmados con HMAC-SHA256.
/// </summary>
public sealed class EmisorTokensJwt(OpcionesJwt opciones, TimeProvider reloj) : IEmisorTokens
{

    /// <summary>
    /// Almacena el estado asociado a Handler.
    /// </summary>
    private static readonly JsonWebTokenHandler Handler = new();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    /// <returns>El resultado de la operación.</returns>
    public TokenAcceso Emitir(Usuario usuario, AccesoEmpresa empresa, Guid sesion, DateTime? reautenticadoEl = null)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(opciones.MinutosAcceso);

        var claims = new List<Claim>
        {
            new(ClaimsSesion.Usuario, usuario.IdPublico.ToString()),
            new(ClaimsSesion.Correo, usuario.Correo),
            new(ClaimsSesion.Nombre, usuario.NombreCompleto),
            new(ClaimsSesion.Sesion, sesion.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (reautenticadoEl is { } reautenticado)
        {
            claims.Add(new Claim(ClaimsSesion.Reautenticado, new DateTimeOffset(reautenticado, TimeSpan.Zero).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));
            if (usuario.MfaHabilitado)
            {
                claims.Add(new Claim(ClaimsSesion.ReautenticadoConMfa, "true"));
            }
        }

        if (usuario.DebeCambiarClave)
        {
            claims.Add(new Claim(ClaimsSesion.DebeCambiarClave, "true"));
        }
        else
        {
            if (empresa is not null)
            {
                claims.Add(new Claim(ClaimsSesion.Empresa, empresa.IdPublico.ToString()));
                claims.Add(new Claim(ClaimsSesion.Perfil, empresa.Perfil));
                claims.AddRange(empresa.Permisos.Select(p => new Claim(ClaimsSesion.Permiso, p)));
            }
        }
        var token = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = opciones.Emisor,
            Audience = opciones.Audiencia,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            SigningCredentials = new SigningCredentials(opciones.ClaveFirma, SecurityAlgorithms.HmacSha256)
        });

        return new TokenAcceso(token, expira);
    }
}