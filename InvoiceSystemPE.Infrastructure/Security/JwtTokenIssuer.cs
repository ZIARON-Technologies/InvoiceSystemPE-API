using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Emite tokens de acceso JWT firmados con HMAC-SHA256.
/// </summary>
public sealed class JwtTokenIssuer(JwtOptions options, TimeProvider clock) : ITokenIssuer
{

    /// <summary>
    /// Almacena el estado asociado a Handler.
    /// </summary>
    private static readonly JsonWebTokenHandler Handler = new();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="session">Valor de entrada 'session'.</param>
    /// <param name="reauthenticatedAt">Fecha (UTC) de la última reautenticación, si la hubo.</param>
    /// <returns>El resultado de la operación.</returns>
    public AccessToken Issue(AppUser user, CompanyAccess company, Guid session, DateTime? reauthenticatedAt = null)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(options.AccessMinutes);

        var claims = new List<Claim>
        {
            new(SessionClaims.User, user.PublicId.ToString()),
            new(SessionClaims.Email, user.Email),
            new(SessionClaims.Name, user.FullName),
            new(SessionClaims.Language, user.LanguageCode),
            new(SessionClaims.Session, session.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (reauthenticatedAt is { } reauthenticated)
        {
            claims.Add(new Claim(SessionClaims.Reauthenticated, new DateTimeOffset(reauthenticated, TimeSpan.Zero).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));
            if (user.MfaEnabled)
            {
                claims.Add(new Claim(SessionClaims.ReauthenticatedWithMfa, "true"));
            }
        }

        if (user.MustChangePassword)
        {
            claims.Add(new Claim(SessionClaims.ForcedCredentialChange, "true"));
        }
        else
        {
            if (company is not null)
            {
                claims.Add(new Claim(SessionClaims.Company, company.PublicId.ToString()));
                claims.Add(new Claim(SessionClaims.Role, company.Role));
                claims.AddRange(company.Permissions.Select(p => new Claim(SessionClaims.Permission, p)));
            }
        }
        var token = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha256)
        });

        return new AccessToken(token, expires);
    }
}